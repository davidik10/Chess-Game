using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PieceMovement : MonoBehaviour
{
    public static PieceMovement I { get; private set; }

    [Header("Cameras (split-screen)")]
    [SerializeField] private Camera whiteCam;   // שמאל
    [SerializeField] private Camera blackCam;   // ימין
    [SerializeField] private Camera fallbackCam; // אופציונלי: אם העכבר מחוץ ל-rects

    [Header("Layers")]
    [SerializeField] private LayerMask boardMask;   // שכבת ה-Tiles
    [SerializeField] private LayerMask piecesMask;  // שכבת הכלים

    [Header("Heights")]
    [SerializeField] private float snapYOffset = 0f;
    [SerializeField] private float liftHeight  = 0.15f;
    [SerializeField] private float boardY      = 0f;

    [Header("Picking (anti mis-pick)")]
    [Tooltip("כמה קטן מאזור ה-Tile לחיפוש כלי בתוך המשבצת (יחס לאורכי ה-Extents).")]
    [SerializeField, Range(0.2f, 0.9f)] private float tileOverlapPadding = 0.45f;
    [Tooltip("גובה חצי-תיבה מינימלי ל-OverlapBox כדי לתפוס גם כלים נמוכים (חיילים).")]
    [SerializeField] private float pieceSearchMinHalfHeight = 0.25f;
    [Tooltip("רדיוס SphereCast fallback כשאין כלי ב-OverlapBox.")]
    [SerializeField] private float spherePickRadius = 0.08f;

    private Transform draggingPiece;
    private Vector3 pieceStartPos;
    private bool isDragging;

    // שדות חדשים לשימוש בבדיקת חוקיות
    private string fromTileName;
    private Transform originalTileTransform;

    // מצב לוח + הקשר חוקים (מוזרק/מאופס ע"י GameManager)
    public ChessBoardState board;
    private readonly RulesContext rules = new RulesContext();

    void Awake()
    {
        if (!fallbackCam) fallbackCam = Camera.main;
        I = this;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryPickPiece();
        }
        if (isDragging && Input.GetMouseButton(0))
        {
            MovePieceToTileUnderMouse(liftHeight);
        }
        if (isDragging && Input.GetMouseButtonUp(0))
        {
            EndDrag();
        }
    }

    void EndDrag()
    {
        if (!draggingPiece)
        {
            isDragging = false;
            return;
        }

        Camera activeCam = GetActiveCam(Input.mousePosition);
        if (!activeCam || !TryGetTileUnderMouse(activeCam, out var tileHit))
        {
            // אין יעד חוקי → החזר למקור
            draggingPiece.position = pieceStartPos;
            draggingPiece = null;
            isDragging = false;
            return;
        }

        Transform targetTile = tileHit.collider.transform;
        string toTileName = targetTile.name;

        // אם לא שמרנו fromTileName (fallback), ננסה שוב
        if (string.IsNullOrEmpty(fromTileName) && TryGetTileUnderMouse(activeCam, out var startGuess))
        {
            fromTileName = startGuess.collider.transform.name;
            originalTileTransform = startGuess.collider.transform;
        }

        var pieceBehaviour = draggingPiece.GetComponent<PieceBehaviour>();
        var movingPiece = new PieceData(pieceBehaviour.type, pieceBehaviour.color);

        if (board == null || string.IsNullOrEmpty(fromTileName))
        {
            draggingPiece.position = pieceStartPos;
            draggingPiece = null;
            isDragging = false;
            return;
        }

        bool ok = MoveValidator.IsPseudoLegalDestination(
            board,
            fromTileName,
            toTileName,
            movingPiece,
            rules
        );

        if (!ok)
        {
            // מהלך לא חוקי → החזר
            if (originalTileTransform != null)
                draggingPiece.position = new Vector3(
                    originalTileTransform.position.x,
                    boardY + snapYOffset,
                    originalTileTransform.position.z
                );
            else
                draggingPiece.position = pieceStartPos;

            draggingPiece = null;
            isDragging = false;
            return;
        }

        // אם חוקי ויש אויב על היעד
        if (board.IsEnemyAt(toTileName, movingPiece.Color))
        {
            if (TryGetPieceOnTile(tileHit.collider, out var pieceOnTarget))
            {
                if (pieceOnTarget && pieceOnTarget.transform != draggingPiece)
                {
                    var enemyBehaviour = pieceOnTarget.GetComponent<PieceBehaviour>();
                    if (enemyBehaviour && enemyBehaviour.color != pieceBehaviour.color)
                    {
                        Destroy(pieceOnTarget.gameObject);
                    }
                }
            }
        }

        // עדכון מצב הלוח
        board.Clear(fromTileName);
        board.SetPiece(toTileName, movingPiece);

        // Snap לכלי ביעד
        Vector3 center = tileHit.collider.bounds.center;
        draggingPiece.position = new Vector3(center.x, boardY + snapYOffset, center.z);

        draggingPiece = null;
        isDragging = false;

        // אפשר להוסיף כאן TurnManager.Next();
    }

    public void MovePieceToTileUnderMouse(float yOffset)
    {
        if (!draggingPiece) return;

        Camera activeCam = GetActiveCam(Input.mousePosition);
        if (!activeCam) return;

        Ray ray = activeCam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit tileHit, 1000f, boardMask))
        {
            Vector3 center = tileHit.collider.bounds.center;
            draggingPiece.position = new Vector3(center.x, boardY + yOffset, center.z);
        }
        else
        {
            draggingPiece.position = pieceStartPos;
        }
    }

    public void TryPickPiece()
    {
        Camera activeCam = GetActiveCam(Input.mousePosition);
        if (!activeCam) return;

        if (!TryGetTileUnderMouse(activeCam, out var tileHit))
            return;

        if (TryGetPieceOnTile(tileHit.collider, out var pieceOnTile))
        {
            StartDrag(pieceOnTile.transform, tileHit.collider.transform);
            return;
        }

        Ray ray = activeCam.ScreenPointToRay(Input.mousePosition);
        if (Physics.SphereCast(ray, spherePickRadius, out var pieceHit, 1000f, piecesMask))
        {
            if (TryGetTileUnderMouse(activeCam, out var startTileHit))
                StartDrag(pieceHit.collider.transform, startTileHit.collider.transform);
            else
                StartDrag(pieceHit.collider.transform, null);
            return;
        }

        if (Physics.Raycast(ray, out var hit, 1000f, piecesMask))
        {
            if (TryGetTileUnderMouse(activeCam, out var startTileHit))
                StartDrag(hit.collider.transform, startTileHit.collider.transform);
            else
                StartDrag(hit.collider.transform, null);
            return;
        }
    }

    void StartDrag(Transform piece, Transform startTile)
    {
        isDragging = true;
        draggingPiece = piece;

        pieceStartPos = draggingPiece.position;

        if (startTile != null)
        {
            originalTileTransform = startTile;
            fromTileName = startTile.name;
        }
        else
        {
            originalTileTransform = null;
            fromTileName = null;
        }

        draggingPiece.position = new Vector3(
            draggingPiece.position.x,
            boardY + liftHeight,
            draggingPiece.position.z
        );
    }

    bool TryGetTileUnderMouse(Camera cam, out RaycastHit tileHit)
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        return Physics.Raycast(ray, out tileHit, 1000f, boardMask);
    }

    bool TryGetPieceOnTile(Collider tileCol, out Collider pieceCol)
    {
        pieceCol = null;
        if (!tileCol) return false;

        Bounds b = tileCol.bounds;
        Vector3 center = b.center;
        Vector3 halfExtents = b.extents * tileOverlapPadding;
        halfExtents.y = Mathf.Max(pieceSearchMinHalfHeight, halfExtents.y);

        Collider[] hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity, piecesMask);
        if (hits == null || hits.Length == 0) return false;

        float best = float.PositiveInfinity;
        Collider bestCol = null;
        foreach (var c in hits)
        {
            float d = (c.transform.position - center).sqrMagnitude;
            if (d < best) { best = d; bestCol = c; }
        }
        pieceCol = bestCol;
        return pieceCol != null;
    }

    public Camera GetActiveCam(Vector2 mouse)
    {
        if (blackCam && blackCam.pixelRect.Contains(mouse)) return blackCam;
        if (whiteCam && whiteCam.pixelRect.Contains(mouse)) return whiteCam;
        return fallbackCam;
    }
}

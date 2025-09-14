using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class TileHoverHighlighter : MonoBehaviour
{
    [Header("Masks & Visuals")]
    [SerializeField] private LayerMask tileLayer;   // שכבת ה-Tiles לרaycast
    [SerializeField] private Material highlightMat; // חומר שקוף/זוהר
    [SerializeField] private float yOffset = 0.01f; // מרחיק מהלוח כדי למנוע Z-fighting
    [SerializeField] private string highlightLayerName = "Default"; // שכבה שהמצלמות מציגות (רצוי "Default" או שכבה ייעודית "Highlight")

    [System.Serializable] public class TileEvent : UnityEvent<string, Transform> {} // (name, tile)
    public TileEvent OnTileClicked;

    [Header("Input Routing")]
    [SerializeField] private PieceMovement pieceMovement; // אם ריק ננסה לקחת PieceMovement.I

    GameObject _hl;            // ה-Quad של ההיילייט
    Transform _lastHover;

    void Awake()
    {
        if (!pieceMovement && PieceMovement.I) pieceMovement = PieceMovement.I;

        // בונים פעם אחת Quad דק להיילייט
        _hl = GameObject.CreatePrimitive(PrimitiveType.Quad);
        _hl.name = "TileHighlight";
        var col = _hl.GetComponent<Collider>();
        if (col) Destroy(col);

        // שכבה שהמצלמות מציגות
        int hlLayer = LayerMask.NameToLayer(highlightLayerName);
        if (hlLayer >= 0) _hl.layer = hlLayer;

        // רוטציה: להשכיב על הלוח
        _hl.transform.rotation = Quaternion.Euler(90, 0, 45);
        _hl.SetActive(false);

        var mr = _hl.GetComponent<MeshRenderer>();
        if (mr)
        {
            if (highlightMat) mr.material = new Material(highlightMat); // אינסטנס כדי לשלוט ב-renderQueue
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // לוודא שההיילייט מצויר מעל הלוח (3080 קצת מעל Transparent רגיל)
            mr.material.renderQueue = Mathf.Max(mr.material.renderQueue, 3080);
        }
    }

    void Update()
    {
        // אם יש UI מעל (כפתורים/Dropdown), אל תעשה היילייט
        if (EventSystem.current && EventSystem.current.IsPointerOverGameObject())
        {
            ClearHighlight();
            return;
        }

        if (!pieceMovement)
        {
            // fallback נסה עוד פעם למצוא (למקרה שנטען מאוחר)
            if (PieceMovement.I) pieceMovement = PieceMovement.I;
            if (!pieceMovement) { ClearHighlight(); return; }
        }

        Camera activeCam = pieceMovement.GetActiveCam(Input.mousePosition);
        if (!activeCam) { ClearHighlight(); return; }

        Ray ray = activeCam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out var hit, 500f, tileLayer))
        {
            var tile = hit.transform;
            if (tile != _lastHover)
            {
                _lastHover = tile;
                PositionHighlight(tile);
            }

            if (Input.GetMouseButtonDown(0))
            {
                OnTileClicked?.Invoke(tile.name, tile);
                // Debug.Log($"Tile clicked: {tile.name}");
            }
        }
        else
        {
            ClearHighlight();
        }
    }

    void PositionHighlight(Transform tile)
    {
        var col = tile.GetComponent<Collider>();
        Bounds b;
        if (col) b = col.bounds;
        else
        {
            var r = tile.GetComponent<Renderer>();
            if (!r) { ClearHighlight(); return; }
            b = r.bounds;
        }

        // מרכז המשבצת + הרמה קטנה מעל פני הלוח
        Vector3 center = b.center;
        center.y += yOffset;
        _hl.transform.position = center;

        // גודל ההיילייט קצת קטן מהטייל
        const float pad = 0.8f;
        _hl.transform.localScale = new Vector3(b.size.x * pad, b.size.z * pad, 1f);

        // לשמור על רוטציה שטוחה
        _hl.transform.rotation = Quaternion.Euler(90, 0, 45);

        _hl.SetActive(true);
    }

    void ClearHighlight()
    {
        _lastHover = null;
        if (_hl && _hl.activeSelf) _hl.SetActive(false);
    }
}

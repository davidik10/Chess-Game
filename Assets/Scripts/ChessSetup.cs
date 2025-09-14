using System.Collections.Generic;
using UnityEngine;

public class ChessSetup : MonoBehaviour
{
    [Header("White Prefabs")]
    public GameObject whitePawn;
    public GameObject whiteRook;
    public GameObject whiteKnight;
    public GameObject whiteBishop;
    public GameObject whiteQueen;
    public GameObject whiteKing;

    [Header("Black Prefabs")]
    public GameObject blackPawn;
    public GameObject blackRook;
    public GameObject blackKnight;
    public GameObject blackBishop;
    public GameObject blackQueen;
    public GameObject blackKing;

    [Header("Options")]
    [Tooltip("שם האובייקט האבא עבור כלים לבנים")]
    public string whiteParentName = "WhitePieces";
    [Tooltip("שם האובייקט האבא עבור כלים שחורים")]
    public string blackParentName = "BlackPieces";
    [Tooltip("הגבהה קלה מעל פני ה-Tile כדי לא לחדור")]
    public float yOffset = 0.0f;
    [Tooltip("לסובב כלים שחורים 180° סביב ציר Y")]
    public bool rotateBlack180 = true;

    private readonly string files = "ABCDEFGH";
    private readonly string backRank = "RNBQKBNR"; // משמאל לימין עבור שורה 1 (הלבנים)

    private Dictionary<string, Transform> tileByName;

    void Reset() { TryAutoFindPrefabs(); }

    [ContextMenu("Place Pieces")]
    public void PlacePieces()
    {
        CacheTiles();
        if (tileByName == null || tileByName.Count < 64)
        {
            Debug.LogError("לא נמצאו כל ה-Tiles לפי שמות A1..H8. ודא ששמות האובייקטים נכונים.");
            return;
        }

        // ננקה הצבות ישנות
        var whiteParent = GetOrCreateParent(whiteParentName);
        var blackParent = GetOrCreateParent(blackParentName);
        ClearChildren(whiteParent);
        ClearChildren(blackParent);

        // לבנים: שורה 2 Pawns, שורה 1 Back rank
        for (int f = 0; f < 8; f++)
        {
            string squarePawn = $"{files[f]}2";
            SpawnOn(whitePawn, squarePawn, whiteParent, false);

            char pieceLetter = backRank[f];
            string squareBack = $"{files[f]}1";
            SpawnOn(GetWhitePrefab(pieceLetter), squareBack, whiteParent, false);
        }

        // שחורים: שורה 7 Pawns, שורה 8 Back rank
        for (int f = 0; f < 8; f++)
        {
            string squarePawn = $"{files[f]}7";
            SpawnOn(blackPawn, squarePawn, blackParent, rotateBlack180);

            char pieceLetter = backRank[f]; // אותה תבנית
            string squareBack = $"{files[f]}8";
            SpawnOn(GetBlackPrefab(pieceLetter), squareBack, blackParent, rotateBlack180);
        }

        Debug.Log("הצבה הושלמה ✔");
    }

    private void CacheTiles()
{
    tileByName = new Dictionary<string, Transform>();
    foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
    {
        if (!t.gameObject.scene.IsValid()) continue; // רק אובייקטים שבסצנה
        string name = t.name.ToUpper();

        // בדיקה אם השם מתחיל ב-TILE_
        if (name.StartsWith("TILE_") && name.Length >= 7)
        {
            // מוציאים את האות והמספר (למשל TILE_A1 -> A1)
            string coord = name.Substring(5); // אחרי TILE_
            if (coord.Length == 2 && files.Contains(coord[0].ToString()))
            {
                if (int.TryParse(coord[1].ToString(), out int rank) && rank >= 1 && rank <= 8)
                {
                    tileByName[coord] = t;
                }
            }
        }
    }
}


    private void SpawnOn(GameObject prefab, string square, Transform parent, bool rotate180)
    {
        if (prefab == null)
        {
            Debug.LogError($"חסר פריפאב לכלי עבור {square}");
            return;
        }
        if (!tileByName.TryGetValue(square.ToUpper(), out Transform tile))
        {
            Debug.LogError($"Tile בשם {square} לא נמצא בסצנה.");
            return;
        }

        Vector3 pos = tile.position;
        pos.y += yOffset;

        var piece = Instantiate(prefab, pos, Quaternion.identity, parent);

        // ניישר למרכז ה-Tile (אם ה-pivot של ה-Tile במרכז, זה בול)
        // אם לא יושב בול – אפשר לשחק עם offset מקומי כאן.

        if (rotate180)
        {
            piece.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }

    private Transform GetOrCreateParent(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) go = new GameObject(name);
        return go.transform;
    }

    private void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            #if UNITY_EDITOR
            DestroyImmediate(parent.GetChild(i).gameObject);
            #else
            Destroy(parent.GetChild(i).gameObject);
            #endif
        }
    }

    private GameObject GetWhitePrefab(char letter)
    {
        switch (letter)
        {
            case 'R': return whiteRook;
            case 'N': return whiteKnight;
            case 'B': return whiteBishop;
            case 'Q': return whiteQueen;
            case 'K': return whiteKing;
            default: return null;
        }
    }
    private GameObject GetBlackPrefab(char letter)
    {
        switch (letter)
        {
            case 'R': return blackRook;
            case 'N': return blackKnight;
            case 'B': return blackBishop;
            case 'Q': return blackQueen;
            case 'K': return blackKing;
            default: return null;
        }
    }

    private void TryAutoFindPrefabs()
    {
        // אופציונלי: להשלים לבד אם שמות הפריפאבים בסצנה תואמים
        // השארתי ריק כדי לא להפריע — תגרור ידנית באינספקטור.
    }
}

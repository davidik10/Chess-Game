// Assets/Editor/SplitFacesToTiles.cs
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
#if PROBUILDER_4_0_OR_NEWER
using UnityEngine.ProBuilder;
#endif

public static class SplitFacesToTiles
{
    // === הגדרות כיוון ברירת מחדל ===
    // אם הלוח “הפוך”, פשוט שנה ל-true/false והריץ שוב את הפקודה של השמות/צביעה.
    static readonly bool WHITE_AT_BOTTOM = true;   // לבן בתחתית? (true = Rank 1 למטה)
static readonly bool FILE_A_AT_LEFT  = true;   // A משמאל? (true = A..H משמאל→ימין)

    // אפשר להגדיר פה חומרים ברירת מחדל (לא חובה)
    // אם תשאיר null – לא נשנה חומרים בכלל.
    static Material defaultWhiteMat = null;
    static Material defaultBlackMat = null;

    [MenuItem("Tools/Chess/Split Selected Mesh Faces To Tiles")]
    public static void SplitSelected()
    {
        var go = Selection.activeGameObject;
        if (!ValidateTarget(go)) return;

        var mf = go.GetComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();

#if PROBUILDER_4_0_OR_NEWER
        var pb = go.GetComponent<ProBuilderMesh>();
        if (pb)
        {
            pb.ToMesh();
            pb.Refresh();
            mf = go.GetComponent<MeshFilter>();
            mr = go.GetComponent<MeshRenderer>();
        }
#endif

        Mesh src = mf.sharedMesh;
        var srcVerts   = src.vertices;
        var srcNormals = src.normals;
        var srcUVs     = new List<Vector2>(); src.GetUVs(0, srcUVs);
        var mats = mr.sharedMaterials;

        int subMeshCount = src.subMeshCount;
        var parent = go.transform;

        // נכבה רנדרר למקור כדי שלא יסתיר את הטיילים החדשים
        mr.enabled = false;

        int tileCounter = 0;

        for (int sm = 0; sm < subMeshCount; sm++)
        {
            var indices = src.GetIndices(sm);
            int triCount = indices.Length / 3;

            for (int t = 0; t < triCount;)
            {
                int trisInTile = Mathf.Min(2, triCount - t); // ריבוע = 2 משולשים

                var newVerts = new List<Vector3>();
                var newNorms = new List<Vector3>();
                var newUVs   = new List<Vector2>();
                var newTris  = new List<int>();
                var remap    = new Dictionary<int, int>();

                for (int k = 0; k < trisInTile * 3; k++)
                {
                    int srcTriIndex = indices[(t * 3) + k];
                    if (!remap.TryGetValue(srcTriIndex, out int newIdx))
                    {
                        newIdx = newVerts.Count;
                        remap[srcTriIndex] = newIdx;

                        newVerts.Add(srcVerts[srcTriIndex]);
                        newNorms.Add((srcNormals != null && srcNormals.Length == srcVerts.Length)
                                     ? srcNormals[srcTriIndex] : Vector3.up);
                        newUVs.Add((srcUVs != null && srcUVs.Count == srcVerts.Length)
                                   ? srcUVs[srcTriIndex] : Vector2.zero);
                    }
                    newTris.Add(newIdx);
                }

                var child = new GameObject($"Tile_{tileCounter:D2}");
                child.transform.SetParent(parent, false);
                var cmf = child.AddComponent<MeshFilter>();
                var cmr = child.AddComponent<MeshRenderer>();

                var m = new Mesh { name = $"TileMesh_{tileCounter:D2}" };
                m.SetVertices(newVerts);
                m.SetTriangles(newTris, 0);
                m.SetNormals(newNorms);
                m.SetUVs(0, newUVs);
                m.RecalculateBounds();
                if (newNorms.Count == 0) m.RecalculateNormals();
                cmf.sharedMesh = m;

                // שמירה על החומר של ה-submesh
                if (sm < mats.Length && mats[sm] != null) cmr.sharedMaterial = mats[sm];
                else if (mats.Length > 0) cmr.sharedMaterial = mats[0];

                var bc = child.AddComponent<BoxCollider>();
                bc.isTrigger = false;

                tileCounter++;
                t += trisInTile;
            }
        }

        // אחרי יצירה: לתת שמות A1..H8 ולצבוע לפי שח/לבן
        NameAndPaintChildren(parent, defaultWhiteMat, defaultBlackMat);

        EditorUtility.DisplayDialog("Split Faces",
            $"נוצרו {tileCounter} Tiles כילדים של '{go.name}'.\nהמקור כובה. בוצעה גם מתן שמות A1..H8 וצביעה (אם הוגדרו חומרים).",
            "OK");
    }

    // אפשר להריץ רק את שלב השמות/צביעה על ילדים קיימים (ללא פיצול מחדש)
    [MenuItem("Tools/Chess/Rename & Paint Tiles Under Selection")]
    public static void RenameAndPaintOnly()
    {
        var go = Selection.activeGameObject;
        if (go == null)
        {
            EditorUtility.DisplayDialog("Rename & Paint", "בחר הורה שמכיל את ה-Tiles כילדים.", "OK");
            return;
        }
        NameAndPaintChildren(go.transform, defaultWhiteMat, defaultBlackMat);
        EditorUtility.DisplayDialog("Rename & Paint", "בוצע מתן שמות A1..H8 וצביעה.", "OK");
    }

    // ---------- Helpers ----------

    static bool ValidateTarget(GameObject go)
    {
        if (go == null)
        {
            EditorUtility.DisplayDialog("Split Faces", "בחר אובייקט בסצנה.", "OK");
            return false;
        }
        var mf = go.GetComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();
        if (!mf || !mr || mf.sharedMesh == null)
        {
            EditorUtility.DisplayDialog("Split Faces", "צריך לבחור Mesh עם MeshFilter + MeshRenderer.", "OK");
            return false;
        }
        return true;
    }

    // נותן שמות A1..H8 + צובע “שחור/לבן” לפי (file+rank) % 2
    static void NameAndPaintChildren(Transform parent, Material whiteMat, Material blackMat)
    {
        // אסוף את כל הילדים שיש להם MeshRenderer (כל Tile חדש)
        var tiles = new List<Transform>();
        foreach (Transform t in parent)
        {
            if (t.GetComponent<MeshRenderer>() != null) tiles.Add(t);
        }
        if (tiles.Count == 0) return;

        // נשתמש במיקומים לוקאליים כדי לסדר 8x8: קודם לפי Z (שורות), ואז לפי X (עמודות)
        tiles.Sort((a, b) =>
        {
            var la = a.localPosition; var lb = b.localPosition;
            int zCmp = la.z.CompareTo(lb.z);
            return zCmp != 0 ? zCmp : la.x.CompareTo(lb.x);
        });

        // אם אין בדיוק 64 – ננסה הכי טוב, אבל נזהיר
        int expected = 64;
        if (tiles.Count != expected)
            Debug.LogWarning($"[Chess] נמצאו {tiles.Count} Tiles. מצפה ל-64. אמשיך בכל זאת לפי 8x8 הראשונים.");

        int cols = 8, rows = 8;
        int count = Mathf.Min(tiles.Count, expected);

        // מפה של אותיות קבצים
        char[] files = new[] { 'A','B','C','D','E','F','G','H' };
        if (!FILE_A_AT_LEFT) System.Array.Reverse(files); // הופך את כיוון ה-A

        // נבנה מטריצה [row][col] לפי הסדר אחרי המיון
        // rowsIndex=0 => השורה עם ה-Z הכי קטן (תחתונה). אם WHITE_AT_BOTTOM=false נהפוך בהמשך.
        Transform[,] grid = new Transform[rows, cols];
        for (int i = 0; i < count; i++)
        {
            int r = i / cols; // 0..7
            int c = i % cols; // 0..7
            grid[r, c] = tiles[i];
        }

        // אם הלבן לא בתחתית, נהפוך את כיוון ה-ranks (כלומר מה שלמטה יהיה Rank 8)
        // בברירת המחדל WHITE_AT_BOTTOM=true => r=0 הוא Rank 1 (תחתית).
        for (int r = 0; r < rows; r++)
        {
            int rankNumber = WHITE_AT_BOTTOM ? (r + 1) : (rows - r); // 1..8 או 8..1

            for (int c = 0; c < cols; c++)
            {
                var t = grid[r, c];
                if (!t) continue;

                int fileIndex = c; // 0..7
                char fileChar = files[fileIndex];

                // אם הלבן למעלה (WHITE_AT_BOTTOM=false), ה"אוריינטציה" עלולה להיות הפוכה גם בעמודות – אם תרצה להפוך גם את העמודות, שנה FILE_A_AT_LEFT.
                string niceName = $"Tile_{fileChar}{rankNumber}";
                t.name = niceName;

                // צביעה: שח/לבן לסירוגין
                // נחשב אינדקסים המייצגים קואורדינטות “שחמטיות” עקביות:
                int logicalCol = FILE_A_AT_LEFT ? c : (cols - 1 - c);
                int logicalRow = WHITE_AT_BOTTOM ? r : (rows - 1 - r);

                bool isBlackSquare = ((logicalCol + logicalRow) % 2) == 1;

                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    // אם הועברו חומרים – נשתמש בהם; אם לא, לא ניגע.
                    if (whiteMat != null && blackMat != null)
                        mr.sharedMaterial = isBlackSquare ? blackMat : whiteMat;
                }
            }
        }
    }

    [MenuItem("Tools/Chess/Rename & Paint Tiles Under Selection", true)]
    static bool ValidateRename()
    {
        return Selection.activeGameObject != null;
    }
}

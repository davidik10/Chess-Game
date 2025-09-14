using UnityEngine;

public class BoardTiler : MonoBehaviour
{
    public Transform boardTransform;     // שורש המשטח של הלוח (הורה של ה-Renderers)
    public int cols = 8, rows = 8;
    public float yOffset = 0.005f;       // מרווח מעל המשטח למנוע ריצוד
    public bool addVisualDebug = false;  // אם תרצה לראות את האריחים
    public Material lightMat, darkMat;   // אופציונלי – לצביעה
    private Transform tilesRoot;
    private Transform[,] tiles;
    [ContextMenu("Build Tiles")]
    public void BuildTiles()
    {
        if (!boardTransform) { Debug.LogError("BoardTiler: boardTransform not set"); return; }

        // 1) איסוף גבולות בעולם מכל ה-Renderers של הלוח
        var renderers = boardTransform.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Debug.LogError("BoardTiler: no Renderers under boardTransform"); return; }
        Bounds worldB = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) worldB.Encapsulate(renderers[i].bounds);

        // 2) המרה ל-Local bounds של boardTransform
        Vector3[] corners =
        {
            new(worldB.min.x, worldB.min.y, worldB.min.z),
            new(worldB.min.x, worldB.min.y, worldB.max.z),
            new(worldB.min.x, worldB.max.y, worldB.min.z),
            new(worldB.min.x, worldB.max.y, worldB.max.z),
            new(worldB.max.x, worldB.min.y, worldB.min.z),
            new(worldB.max.x, worldB.min.y, worldB.max.z),
            new(worldB.max.x, worldB.max.y, worldB.min.z),
            new(worldB.max.x, worldB.max.y, worldB.max.z),
        };
        Vector3 lMin = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 lMax = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        foreach (var c in corners)
        {
            var lc = boardTransform.InverseTransformPoint(c);
            lMin = Vector3.Min(lMin, lc);
            lMax = Vector3.Max(lMax, lc);
        }
        Vector3 lSize = lMax - lMin;                 // גודל בלוקאל
        Vector3 lCenter = (lMin + lMax) * 0.5f;      // מרכז בלוקאל

        // 3) לזהות את מישור הלוח (אם Z≈0 נשתמש ב-XY)
        bool planeIsXZ = lSize.z > lSize.y;
        float cellU = lSize.x / cols;                // תמיד ציר X לרוחב
        float cellV = (planeIsXZ ? lSize.z : lSize.y) / rows;

        // 4) מחיקת Tiles ישנים
        var existing = boardTransform.Find("Tiles");
        if (existing) DestroyImmediate(existing.gameObject);
        var tilesRoot = new GameObject("Tiles").transform;
        tilesRoot.SetParent(boardTransform, false);

        // 5) יצירה
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var tile = new GameObject($"Tile ({c},{r})");
                tile.transform.SetParent(tilesRoot, false);

                // מרכז האריח בלוקאל (X תמיד אופקי; V הוא Z או Y)
                float localX = lMin.x + (c + 0.5f) * cellU;
                float localV = (planeIsXZ ? lMin.z : lMin.y) + (r + 0.5f) * cellV;

                Vector3 localPos = planeIsXZ
                    ? new Vector3(localX, lCenter.y + yOffset, localV) // מישור XZ
                    : new Vector3(localX, localV + yOffset, lCenter.z); // מישור XY

                tile.transform.localPosition = localPos;
                tile.transform.localRotation = planeIsXZ
                    ? Quaternion.Euler(0, 0, 0)
                    : Quaternion.Euler(90, 0, 0); // ליישר אם זה על XY

                // BoxCollider כ-Trigger
                var bc = tile.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                if (planeIsXZ)
                    bc.size = new Vector3(cellU * 0.98f, 0.01f, cellV * 0.98f);
                else
                    bc.size = new Vector3(cellU * 0.98f, cellV * 0.98f, 0.01f);

                // ויזואל אופציונלי – Quad עם חומר
                if (addVisualDebug)
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    DestroyImmediate(quad.GetComponent<Collider>());
                    quad.name = "Visual";
                    quad.transform.SetParent(tile.transform, false);
                    quad.transform.localRotation = Quaternion.Euler(90, 0, 0); // שישכב
                    quad.transform.localScale = new Vector3(cellU * 0.98f, cellV * 0.98f, 1f);

                    var mr = quad.GetComponent<MeshRenderer>();
                    if (mr)
                    {
                        bool dark = ((c + r) % 2) == 1;
                        if (dark && darkMat) mr.sharedMaterial = darkMat;
                        else if (!dark && lightMat) mr.sharedMaterial = lightMat;
                    }
                }
            }
        }
        tilesRoot = boardTransform.Find("Tiles");
        tiles = new Transform[cols, rows];

        for (int r = 0; r < rows; r++)
        for (int c = 0; c < cols; c++)
        {
            var t = tilesRoot.Find($"Tile ({c},{r})");
            if (t) tiles[c, r] = t;
        }
    }
    public bool TryGetTile(int col, int row, out Transform tile)
{
    tile = null;
    if (tilesRoot == null) tilesRoot = boardTransform.Find("Tiles");
    if (tiles == null || tiles.GetLength(0) != cols || tiles.GetLength(1) != rows)
    {
        // ניסיון lazy למלא אם לא מולא קודם
        tiles = new Transform[cols, rows];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                tiles[c, r] = tilesRoot ? tilesRoot.Find($"Tile ({c},{r})") : null;
    }
    if (col < 0 || row < 0 || col >= cols || row >= rows) return false;
    tile = tiles[col, row];
    return tile != null;
}

public Vector3 GetTileCenterWorld(int col, int row)
{
    if (!TryGetTile(col, row, out var t))
        return boardTransform.position; // fallback
    return t.position; // ה‑Tile כבר ממוקם בדיוק מעל מרכז הריבוע
}
}

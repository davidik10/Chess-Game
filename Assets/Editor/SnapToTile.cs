using UnityEditor;
using UnityEngine;

public class SnapToTile : EditorWindow
{
    GameObject piece;
    GameObject tile;
    float yOffset = 0.01f;

    [MenuItem("Tools/Chess/Snap Piece To Tile")]
    static void ShowWin() => GetWindow<SnapToTile>("Snap Piece");

    void OnGUI()
    {
        piece = (GameObject)EditorGUILayout.ObjectField("Piece", piece, typeof(GameObject), true);
        tile  = (GameObject)EditorGUILayout.ObjectField("Tile",  tile,  typeof(GameObject), true);
        yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

        if (GUILayout.Button("Snap"))
        {
            if (!piece || !tile) { Debug.LogError("בחר גם כלי וגם משבצת."); return; }

            // מציאת bounds של המשבצת
            Bounds b = new Bounds(tile.transform.position, Vector3.zero);
            var rends = tile.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            }
            else
            {
                var cols = tile.GetComponentsInChildren<Collider>();
                if (cols.Length == 0) { Debug.LogError("למשבצת אין Renderer/Collider."); return; }
                b = cols[0].bounds;
                for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
            }

            Vector3 pos = b.center;
            pos.y = b.max.y + yOffset;

            Undo.RecordObject(piece.transform, "Snap Piece To Tile");
            piece.transform.position = pos;
        }
    }
}

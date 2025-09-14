using UnityEngine;
// using Chess.Core; // אם ChessCore בתוך namespace, הוסף אותו כאן

public class TileCoord : MonoBehaviour
{
    // 0..7 (A..H)
    [Tooltip("0..7 for A..H")]
    public int file;

    // 0..7 (1..8)
    [Tooltip("0..7 for 1..8")]
    public int rank;

    // נקרא כשמוסיפים את הקומפוננטה או משנים שם
    void Reset()      => ParseFromName();
    void OnValidate() => ParseFromName();

    // נוחות: להחזיר Square מה-Core
    public ChessCore.Square AsSquare() => new ChessCore.Square(file, rank);

    void ParseFromName()
    {
        string n = gameObject.name.Trim();

        // מצפה בדיוק לשם באורך 2, למשל "A1"
        if (n.Length != 2)
        {
            WarnBadName(n, "expected exactly 2 characters like \"A1\"");
            return;
        }

        char f = n[0]; // אות A..H (או a..h)
        char r = n[1]; // ספרה 1..8

        if (!IsFileChar(f) || !IsRankChar(r))
        {
            WarnBadName(n, "first must be A..H, second must be 1..8");
            return;
        }

        file = char.ToUpperInvariant(f) - 'A'; // 'A'..'H' -> 0..7
        rank = r - '1';                         // '1'..'8' -> 0..7
    }

    static bool IsFileChar(char c) => (c >= 'A' && c <= 'H') || (c >= 'a' && c <= 'h');
    static bool IsRankChar(char c) => (c >= '1' && c <= '8');

    static void WarnBadName(string name, string reason)
    {
        Debug.LogWarning($"TileCoord: bad tile name \"{name}\" ({reason}). Use names like A1, H7.");
    }
}

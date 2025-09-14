using System.Collections.Generic;         // נשתמש ב-List<T> להחזרת רשימות מהלכים

/// הקשר כללי לחוקים — פרמטרים גלובליים שמשפיעים על יצירת מהלכים
public sealed class RulesContext
{
    // לאן "פונים" רגלים לבנים ושחורים מבחינת אינדקס rank פנימי (0..7).
    // ברירת מחדל: לבן מתקדם כלפי מעלה (r+1), שחור כלפי מטה (r-1).
    public int whiteForward = +1;
    public int blackForward = -1;

    // אפשר להוסיף כאן בהמשך דגלים למצבים מיוחדים (זכויות הצרחה, רישום מעבר כפול אחרון לאנ-פאסן, ועוד)
    // דוגמה לעתיד:
    // public bool whiteCanCastleKingSide;
    // public bool whiteCanCastleQueenSide;
    // public bool blackCanCastleKingSide;
    // public bool blackCanCastleQueenSide;
    // public string? enPassantTarget; // ריבוע מטרה אפשרי לאנ-פאסן
}

/// כל טיפוס כלי יממש את הממשק הזה כדי להחזיר "פסאודו-מהלכים"
/// פסאודו-מהלכים = תואמים דפוס תנועה + חסימות/תפיסות, אבל *עדיין לא* מסוננים לפי "האם המלך נשאר בשח".
public interface IPieceRule
{
    /// board  - מצב הלוח (מי יושב על כל שם משבצת)
    /// fromTile - מאיפה הכלי מתחיל (למשל "A1")
    /// side   - צבע הכלי (White/Black)
    /// ctx    - הקשר חוקים (כיוונים לרגלים וכו')
    /// מחזיר: רשימת שמות משבצות חוקיות-למחצה שהכלי יכול להגיע אליהן בתור הזה
    List<string> GetPseudoLegalMoves(ChessBoardState board, string fromTile, PieceColor side, RulesContext ctx);
}

// כלל התנועה של צריח: נע בקווים ישרים (ימין/שמאל/למעלה/למטה) עד חסימה.
public sealed class RookRule : IPieceRule
{
    // ארבעת הכיוונים האפשריים, כמקדמי צעד על (file, rank):
    // (df,dr) = שינוי באינדקס עמודה ובאינדקס שורה בכל צעד.
    private static readonly (int df, int dr)[] Directions = new[]
    {
        ( 1, 0),  // ימינה: file+1
        (-1, 0),  // שמאלה: file-1
        ( 0, 1),  // למעלה: rank+1
        ( 0,-1),  // למטה:  rank-1
    };

    // מחזיר את כל ה"פסאודו-מהלכים" של צריח מריבוע מוצא נתון.
    public List<string> GetPseudoLegalMoves(ChessBoardState board, string fromTile, PieceColor side, RulesContext ctx)
    {
        var result = new List<string>();                           // נאסוף לכאן את היעדים
        if (!ChessCoords.TryParse(fromTile, out int f, out int r)) // ממירים "A1" -> (f,r) 0..7
            return result;                                         // אם קלט לא חוקי, מחזירים ריק

        foreach (var (df, dr) in Directions) // עבור כל כיוון בסיסי
        {
            int nf = f;                       // מתחילים מנקודת המוצא
            int nr = r;

            while (true)                      // מתקדמים "צעד צעד" באותו כיוון עד עצירה
            {
                nf += df;                     // צעד אחד בכיוון הנוכחי
                nr += dr;

                if (!ChessCoords.TryMake(nf, nr, out var to))      // אם יצאנו מהלוח (0..7)
                    break;                                         // מפסיקים את הכיוון

                if (board.IsAllyAt(to, side))                      // בן-ברית חוסם
                    break;                                         // אי אפשר לדרוך עליו או לעבור דרכו

                result.Add(to);                                    // ריק או אויב: מותר להוסיף את היעד

                if (board.IsEnemyAt(to, side))                     // אם נחתנו על אויב
                    break;                                         // עוצרים — אי אפשר להמשיך מעבריו
            }
        }

        return result;
    }
}

public sealed class KnightRule : IPieceRule
{
    // כל הקפיצות האפשריות יחסית לנקודת המוצא: (±1,±2) ו-(±2,±1)
    private static readonly (int df, int dr)[] Jumps = new[]
    {
        ( 1, 2), ( 2, 1), ( 2,-1), ( 1,-2),
        (-1,-2), (-2,-1), (-2, 1), (-1, 2),
    };

    public List<string> GetPseudoLegalMoves(ChessBoardState board, string fromTile, PieceColor side, RulesContext ctx)
    {
        var result = new List<string>();
        if (!ChessCoords.TryParse(fromTile, out int f, out int r))
            return result; // אם הקלט לא חוקי — מחזירים רשימה ריקה

        foreach (var (df, dr) in Jumps)      // נבדוק את כל 8 היעדים האפשריים
        {
            int nf = f + df;
            int nr = r + dr;

            if (!ChessCoords.TryMake(nf, nr, out var to))
                continue;                    // יעד מחוץ ללוח — מדלגים

            if (board.IsAllyAt(to, side))
                continue;                    // אי אפשר לנחות על בן-ברית

            // אם ריק או אויב — זה יעד פסאודו-חוקי
            result.Add(to);
        }

        return result;
    }
}
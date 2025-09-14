using System;
using System.Collections.Generic;

public static class MoveRulesDispatcher
{
    // יוצרים מופעים בודדים של הגנרטורים. אין בהם state כך שאפשר לשתף.
    private static readonly RookRule rook = new RookRule();
    private static readonly KnightRule knight = new KnightRule();
    // בעתיד נוסיף כאן BishopRule, QueenRule, KingRule, PawnRule ...

    /// מחזיר את רשימת הפסאודו-מהלכים לכלי לפי סוגו.
    public static List<string> GetPseudoLegalMoves(
        ChessBoardState board,
        string fromTile,
        PieceData piece,
        RulesContext ctx)
    {
        return piece.Type switch
        {
            PieceType.Rook   => rook.GetPseudoLegalMoves(board, fromTile, piece.Color, ctx),
            PieceType.Knight => knight.GetPseudoLegalMoves(board, fromTile, piece.Color, ctx),
            _ => new List<string>() // אם עוד לא מימשנו את הסוג הזה
        };
    }
}

public static class MoveValidator
{
    /// בודק אם 'toTile' נכלל ברשימת המהלכים הפסאודו-חוקיים.
    public static bool IsPseudoLegalDestination(
        ChessBoardState board,
        string fromTile,
        string toTile,
        PieceData piece,
        RulesContext ctx)
    {
        var moves = MoveRulesDispatcher.GetPseudoLegalMoves(board, fromTile, piece, ctx);

        // נעבור על הרשימה ונחפש אם היעד שווה (השוואה לא תלויה באותיות גדולות/קטנות)
        foreach (var m in moves)
        {
            if (string.Equals(m, toTile, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}

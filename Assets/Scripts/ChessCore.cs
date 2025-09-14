using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChessCore : MonoBehaviour
{
    public enum pieceType { Pawn, Knight, Bishop, Rook, Queen, King };
    public enum PieceColor { White, Black };
    
    public readonly struct Square
    {
        public readonly int file; // 0..7 = A..H
        public readonly int rank; // 0..7 = 1..8

        public Square(int file, int rank)
        {
            this.file = file;
            this.rank = rank;
        }

        public bool IsOnBoard => file >= 0 && file < 8 && rank >= 0 && rank < 8;

        public override string ToString() => $"{(char)('A' + file)}{rank + 1}";

    }

    public sealed class PieceData
    {
        public pieceType Type;
        public PieceColor Color;

        public PieceData() { }

        public PieceData(pieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
        }
    }

    public sealed class BoardState
    {
        // grid[file, rank] — 0..7 על 0..7
        private readonly PieceData[,] grid = new PieceData[8, 8];

        // גישה לפי אינדקסים
        public PieceData this[int f, int r] => grid[f, r];

        // גישה נוחה לפי Square
        public PieceData this[Square s] => grid[s.file, s.rank];

        // הנחת כלי בריבוע
        public void Place(Square s, PieceData p) => grid[s.file, s.rank] = p;

        // ניקוי ריבוע
        public void Clear(Square s) => grid[s.file, s.rank] = null;

        // בדיקות עזר
        public bool IsEmpty(Square s) => this[s] == null;

        public bool IsAllyAt(Square s, PieceColor me) => this[s]?.Color == me;

        public bool IsEnemyAt(Square s, PieceColor me)
            => this[s]?.Color is PieceColor c && c != me;
    }
}

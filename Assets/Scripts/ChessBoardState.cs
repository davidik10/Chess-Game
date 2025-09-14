using System;
using System.Collections.Generic;

public sealed class ChessBoardState
{
    private readonly Dictionary<string, PieceData> _cells =
        new Dictionary<string, PieceData>(StringComparer.OrdinalIgnoreCase);

    public PieceData GetPiece(string tile) =>
        _cells.TryGetValue(tile, out var p) ? p : null;

    public void SetPiece(string tile, PieceData piece) =>
        _cells[tile] = piece;

    public void Clear(string tile) =>
        _cells.Remove(tile);

    public bool IsEmpty(string tile) => !_cells.ContainsKey(tile);

    public bool IsAllyAt(string tile, PieceColor me) =>
        _cells.TryGetValue(tile, out var p) && p != null && p.Color == me;

    public bool IsEnemyAt(string tile, PieceColor me) =>
        _cells.TryGetValue(tile, out var p) && p != null && p.Color != me;
}

public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }
public enum PieceColor { White, Black }

public sealed class PieceData
{
    public PieceType Type;
    public PieceColor Color;

    public PieceData(PieceType t, PieceColor c) { Type = t; Color = c; }
}

public static class ChessCoords
{
    // Parse "A1".."H8" -> indices f (file 0..7), r (rank 0..7)
    public static bool TryParse(string name, out int f, out int r)
    {
        f = r = -1;
        if (string.IsNullOrWhiteSpace(name) || name.Length != 2) return false;

        char fileChar = char.ToUpperInvariant(name[0]); // 'A'..'H'
        char rankChar = name[1];                         // '1'..'8'
        if (fileChar < 'A' || fileChar > 'H') return false;
        if (rankChar < '1' || rankChar > '8') return false;

        f = fileChar - 'A';
        r = rankChar - '1';
        return true;
    }

    // Make indices 0..7 back to "A1".."H8"
    public static bool TryMake(int f, int r, out string name)
    {
        name = "";
        if (f < 0 || f > 7 || r < 0 || r > 7) return false;
        name = $"{(char)('A' + f)}{(char)('1' + r)}";
        return true;
    }
}

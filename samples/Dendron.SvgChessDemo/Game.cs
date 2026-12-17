namespace Dendron.SvgChessDemo;

internal sealed class Piece(int id, bool white, char glyph, int square)
{
    public int Id { get; } = id;
    public bool White { get; } = white;
    public char Glyph { get; } = glyph;
    public int Square { get; set; } = square; // 0 = a8, 63 = h1
    public bool Captured { get; set; }
}

/// <summary>
/// Just enough chess to exercise the UI: turns alternate and you cannot take your
/// own piece. Move legality is deliberately not checked.
/// </summary>
internal sealed class Game
{
    private const string BackRank = "♜♞♝♛♚♝♞♜";

    public Game()
    {
        var id = 0;
        for (var file = 0; file < 8; file++)
        {
            Pieces.Add(new Piece(id++, false, BackRank[file], file));
            Pieces.Add(new Piece(id++, false, '♟', 8 + file));
            Pieces.Add(new Piece(id++, true, '♟', 48 + file));
            Pieces.Add(new Piece(id++, true, BackRank[file], 56 + file));
        }
    }

    public List<Piece> Pieces { get; } = [];
    public List<string> Moves { get; } = [];
    public bool WhiteToMove => Moves.Count % 2 == 0;

    public Piece? At(int square) => Pieces.Find(p => !p.Captured && p.Square == square);

    /// <summary>Returns the captured piece, if any.</summary>
    public Piece? Move(Piece piece, int target)
    {
        var captured = At(target);
        if (captured is not null) captured.Captured = true;

        Moves.Add($"{piece.Glyph}︎ {Name(piece.Square)}{(captured is null ? "–" : "×")}{Name(target)}");
        piece.Square = target;
        return captured;
    }

    public static string Name(int square) => $"{(char)('a' + square % 8)}{8 - square / 8}";
}

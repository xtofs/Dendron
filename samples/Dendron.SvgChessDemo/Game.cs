namespace Dendron.SvgChessDemo;

internal enum PieceKind { Pawn, Knight, Bishop, Rook, Queen, King }

internal sealed class Piece(int id, bool white, PieceKind kind, int square)
{
    public int Id { get; } = id;
    public bool White { get; } = white;
    public PieceKind Kind { get; } = kind;

    /// <summary>The lowercase kind, as used in the sprite names ("rook" in "white-rook").</summary>
    public string Name => Kind.ToString().ToLowerInvariant();

    /// <summary>Letter for the move list: N, B, R, Q, K; empty for a pawn.</summary>
    public string Letter => Kind switch { PieceKind.Pawn => "", PieceKind.Knight => "N", _ => Name[..1].ToUpperInvariant() };
    public int Square { get; set; } = square; // 0 = a8, 63 = h1
    public bool Captured { get; set; }
}

/// <summary>
/// Just enough chess to exercise the UI: turns alternate and you cannot take your
/// own piece. Move legality is deliberately not checked.
/// </summary>
internal sealed class Game
{
    private static readonly PieceKind[] BackRank =
        [PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen, PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook];

    public Game()
    {
        var id = 0;
        for (var file = 0; file < 8; file++)
        {
            Pieces.Add(new Piece(id++, false, BackRank[file], file));
            Pieces.Add(new Piece(id++, false, PieceKind.Pawn, 8 + file));
            Pieces.Add(new Piece(id++, true, PieceKind.Pawn, 48 + file));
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

        Moves.Add($"{piece.Letter}{Name(piece.Square)}{(captured is null ? "–" : "×")}{Name(target)}");
        piece.Square = target;
        return captured;
    }

    public static string Name(int square) => $"{(char)('a' + square % 8)}{8 - square / 8}";
}

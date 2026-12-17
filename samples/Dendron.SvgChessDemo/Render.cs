namespace Dendron.SvgChessDemo;

/// <summary>Markup generation: interpolated strings that escape their values.</summary>
internal static class Render
{
    private const int Size = 100;

    public static Html Board(Game game) =>
        $"""<svg viewBox="0 0 800 800" xmlns="http://www.w3.org/2000/svg">{Enumerable.Range(0, 64).Select(Square)}{game.Pieces.Where(p => !p.Captured).Select(Piece)}</svg>""";

    /// <summary>
    /// creates SVG markup for a square on the chessboard.
    /// </summary>
    /// <param name="square"></param>
    /// <returns></returns>
    private static Html Square(int square)
    {
        // column, row
        var (file, rank) = (square % 8, square / 8);
        var shade = (rank + file) % 2 == 0 ? "light" : "dark";
        return $"""<rect id="{Game.Name(square)}" class="square {shade}" data-square="{square}" x="{file * Size}" y="{rank * Size}" width="{Size}" height="{Size}"/>""";
    }

    /// <summary>
    /// creates SVG markup for a chess piece.
    /// </summary>
    /// <param name="piece"></param>
    /// <returns></returns>
    // U+FE0E asks for the text glyph; some platforms would otherwise draw ♟ as emoji.
    private static Html Piece(Piece piece) =>
        $"""<g id="piece{piece.Id}" class="piece {(piece.White ? "white" : "black")}" transform="{Transform(piece.Square)}"><text x="50" y="70">{piece.Glyph}{'︎'}</text></g>""";

    /// <summary>
    /// creates an SVG transform to position pieces and squares on the chessboard.
    /// </summary>
    /// <param name="square"></param>
    /// <returns></returns>
    public static string Transform(int square) =>
        $"translate({square % 8 * Size} {square / 8 * Size})";

    // One list item per full move: White's ply, then Black's, an em space apart.
    public static Html Moves(Game game) =>
        $"{game.Moves.Chunk(2).Select(plies => (Html)$"<li>{string.Join('\u2003', plies)}</li>")}";
}

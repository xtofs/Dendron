using static Dendron.HtmlRendering;

namespace Dendron.SvgChessDemo;

/// <summary>Markup generation: interpolated strings that escape their values.</summary>
internal static class Render
{
    private const int Size = 100;

    // The board is a pattern (two squares by two, repeated) behind 64 transparent squares that
    // only exist to take clicks and show the selection. The pieces are <use> references to the
    // symbols of the sprite sheet, a separate file (ui/pieces.svg) next to the page.
    public static Html Board(Game game) =>
        Html($"""<svg viewBox="0 0 800 800" xmlns="http://www.w3.org/2000/svg"><defs><pattern id="board-squares" width="{2 * Size}" height="{2 * Size}" patternUnits="userSpaceOnUse"><rect width="{2 * Size}" height="{2 * Size}" fill="#f0d9b5"/><rect width="{Size}" height="{Size}" fill="#b58863"/><rect x="{Size}" y="{Size}" width="{Size}" height="{Size}" fill="#b58863"/></pattern></defs><rect width="800" height="800" fill="url(#board-squares)"/>{Enumerable.Range(0, 64).Select(Square)}{game.Pieces.Where(p => !p.Captured).Select(Piece)}</svg>""");

    /// <summary>
    /// creates SVG markup for a square on the chessboard.
    /// </summary>
    private static Html Square(int square)
    {
        var (file, rank) = (square % 8, square / 8);
        return Html($"""<rect id="{Game.Name(square)}" class="square" data-square="{square}" x="{file * Size}" y="{rank * Size}" width="{Size}" height="{Size}"/>""");
    }

    /// <summary>
    /// creates SVG markup for a chess piece: a reference to its symbol in pieces.svg.
    /// </summary>
    private static Html Piece(Piece piece) =>
        Html($"""<g id="piece{piece.Id}" class="piece {(piece.White ? "white" : "black")}" transform="{Transform(piece.Square)}"><use href="pieces.svg#{(piece.White ? "white" : "black")}-{piece.Name}" width="{Size}" height="{Size}"/></g>""");

    /// <summary>
    /// creates an SVG transform to position pieces and squares on the chessboard.
    /// </summary>
    /// <param name="square"></param>
    /// <returns></returns>
    public static string Transform(int square) =>
        Invariant($"translate({square % 8 * Size} {square / 8 * Size})");

    // One list item per full move: White's ply, then Black's, an em space apart.
    public static Html Moves(Game game) =>
        Html.Each(game.Moves.Chunk(2), plies => $"<li>{string.Join('\u2003', plies)}</li>");
}

using System.Text;

namespace Dendron.SvgChessDemo;

/// <summary>Markup generation: plain C# strings, no framework involved.</summary>
internal static class PlainChess
{
    private const int Size = 100;

    public static string Board(Game game)
    {
        var svg = new StringBuilder("""<svg viewBox="0 0 800 800" xmlns="http://www.w3.org/2000/svg">""");

        for (var square = 0; square < 64; square++)
        {
            // column, row
            var (file, rank) = (square % 8, square / 8);
            var shade = (rank + file) % 2 == 0 ? "light" : "dark";
            svg.Append($"""<rect id="{Game.Name(square)}" class="square {shade}" data-square="{square}" x="{file * Size}" y="{rank * Size}" width="{Size}" height="{Size}"/>""");
        }

        foreach (var piece in game.Pieces.Where(p => !p.Captured))
        {
            // U+FE0E asks for the text glyph; some platforms would otherwise draw ♟ as emoji.
            svg.Append($"""<g id="piece{piece.Id}" class="piece {(piece.White ? "white" : "black")}" transform="{Transform(piece.Square)}"><text x="50" y="70">{piece.Glyph}{'︎'}</text></g>""");
        }

        return svg.Append("</svg>").ToString();
    }

    public static string Transform(int square) =>
        $"translate({square % 8 * Size} {square / 8 * Size})";

    // One list item per full move: White's ply, then Black's.
    public static string Moves(Game game) =>
        string.Concat(game.Moves.Chunk(2).Select(plies => $"<li>{string.Join("&emsp;", plies)}</li>"));
}

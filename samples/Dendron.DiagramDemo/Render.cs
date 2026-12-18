using static Dendron.HtmlRendering;

namespace Dendron.DiagramDemo;

/// <summary>
/// Markup generation: interpolated strings that escape their values. The helpers that return an
/// attribute value use Invariant, so numbers read the same in every culture.
/// </summary>
internal static class Render
{
    public static Html Shapes(Diagram diagram, Shape? selected) =>
        Html.Each(diagram.Shapes, s => Markup(s, s == selected));

    private static Html Markup(Shape s, bool selected)
    {
        Html body = s.Kind switch
        {
            ShapeKind.Rectangle => Html($"""<rect id="body{s.Id}" width="{s.Width}" height="{s.Height}" fill="{s.Colour}"/>"""),
            _ => Html($"""<ellipse id="body{s.Id}" cx="{s.Width / 2}" cy="{s.Height / 2}" rx="{s.Width / 2}" ry="{s.Height / 2}" fill="{s.Colour}"/>"""),
        };

        return Html($"""<g id="shape{s.Id}" class="shape{(selected ? " selected" : "")}" data-shape="{s.Id}" transform="{Transform(s)}">{body}<text id="text{s.Id}" x="{s.Width / 2}" y="{s.Height / 2}">{s.Label}</text></g>""");
    }

    public static Html Links(Diagram diagram) =>
        Html.Each(diagram.Links, l => $"""<path id="link{l.Id}" class="link" d="{Path(l)}"/>""");

    public static string Transform(Shape s) => Invariant($"translate({s.X} {s.Y})");

    // One attribute for both ends, so a link cannot be seen half moved.
    public static string Path(Link link)
    {
        var (from, to) = (link.From, link.To);
        return Invariant(
            $"M {from.X + from.Width / 2} {from.Y + from.Height / 2} L {to.X + to.Width / 2} {to.Y + to.Height / 2}");
    }
}

using System.Globalization;

namespace Dendron.DiagramDemo;

/// <summary>
/// Markup generation: interpolated strings that escape their values. The strings passed to
/// SetAttribute are formatted here too, and have to be culture-independent by hand.
/// </summary>
internal static class Render
{
    public static Html Shapes(Diagram diagram, Shape? selected) =>
        $"{diagram.Shapes.Select(s => Markup(s, s == selected))}";

    private static Html Markup(Shape s, bool selected)
    {
        Html body = s.Kind switch
        {
            ShapeKind.Rectangle => $"""<rect id="body{s.Id}" width="{s.Width}" height="{s.Height}" fill="{s.Colour}"/>""",
            _ => $"""<ellipse id="body{s.Id}" cx="{s.Width / 2}" cy="{s.Height / 2}" rx="{s.Width / 2}" ry="{s.Height / 2}" fill="{s.Colour}"/>""",
        };

        return $"""<g id="shape{s.Id}" class="shape{(selected ? " selected" : "")}" data-shape="{s.Id}" transform="{Transform(s)}">{body}<text id="text{s.Id}" x="{s.Width / 2}" y="{s.Height / 2}">{s.Label}</text></g>""";
    }

    public static Html Links(Diagram diagram) =>
        $"""{diagram.Links.Select(l => (Html)$"""<path id="link{l.Id}" class="link" d="{Path(l)}"/>""")}""";

    public static string Transform(Shape s) => FormattableString.Invariant($"translate({s.X} {s.Y})");

    // One attribute for both ends, so a link cannot be seen half moved.
    public static string Path(Link link)
    {
        var (from, to) = (link.From, link.To);
        return FormattableString.Invariant(
            $"M {from.X + from.Width / 2} {from.Y + from.Height / 2} L {to.X + to.Width / 2} {to.Y + to.Height / 2}");
    }

    public static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}

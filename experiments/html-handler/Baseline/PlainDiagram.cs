using System.Globalization;
using System.Net;
using System.Text;

namespace Dendron.DiagramDemo;

/// <summary>Markup generation: plain C# strings. Numbers are culture-independent.</summary>
internal static class PlainDiagram
{
    public static string Shapes(Diagram diagram, Shape? selected)
    {
        var svg = new StringBuilder();
        foreach (var s in diagram.Shapes)
        {
            var selection = s == selected ? " selected" : "";
            svg.Append(FormattableString.Invariant(
                $"""<g id="shape{s.Id}" class="shape{selection}" data-shape="{s.Id}" transform="{Transform(s)}">"""));
            svg.Append(s.Kind == ShapeKind.Rectangle
                ? FormattableString.Invariant($"""<rect id="body{s.Id}" width="{s.Width}" height="{s.Height}" fill="{s.Colour}"/>""")
                : FormattableString.Invariant($"""<ellipse id="body{s.Id}" cx="{s.Width / 2}" cy="{s.Height / 2}" rx="{s.Width / 2}" ry="{s.Height / 2}" fill="{s.Colour}"/>"""));
            svg.Append(FormattableString.Invariant(
                $"""<text id="text{s.Id}" x="{s.Width / 2}" y="{s.Height / 2}">{WebUtility.HtmlEncode(s.Label)}</text></g>"""));
        }
        return svg.ToString();
    }

    public static string Links(Diagram diagram) =>
        string.Concat(diagram.Links.Select(l => $"""<path id="link{l.Id}" class="link" d="{Path(l)}"/>"""));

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

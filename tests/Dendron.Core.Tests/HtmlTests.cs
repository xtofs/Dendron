using System.Globalization;
using Xunit;

namespace Dendron.Tests;

public class HtmlTests
{
    private const string Hostile = "\"'><script>&";
    private const string Encoded = "&quot;&#39;&gt;&lt;script&gt;&amp;";

    private static string Text(Html html) => html.ToString();

    [Fact]
    public void Values_are_escaped_and_literals_are_not() =>
        Assert.Equal($"<p title=\"{Encoded}\">{Encoded}</p>", Text($"<p title=\"{Hostile}\">{Hostile}</p>"));

    [Fact]
    public void Objects_and_characters_are_escaped()
    {
        object value = new Uri("http://example.com/?a=1&b=2");
        Assert.Equal("http://example.com/?a=1&amp;b=2 &lt;", Text($"{value} {'<'}"));
    }

    [Fact]
    public void Numbers_and_dates_ignore_the_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("1.5 0.50 -3 2.25 2026-12-16",
                Text($"{1.5} {0.5:F2} {-3} {2.25m} {new DateOnly(2026, 12, 16):yyyy-MM-dd}"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void A_very_long_number_format_still_works() =>
        Assert.Equal("1." + new string('0', 80), Text($"{1.0:F80}"));

    [Fact]
    public void Null_adds_nothing() =>
        Assert.Equal("[]", Text($"[{(string?)null}{(int?)null}{(Html?)null}]"));

    [Fact]
    public void Fragments_are_not_escaped_twice()
    {
        Html inner = $"<b>{Hostile}</b>";
        Assert.Equal($"<i><b>{Encoded}</b></i>", Text($"<i>{inner}</i>"));
    }

    [Fact]
    public void Collections_of_fragments_are_joined()
    {
        var items = new[] { "a", "<" };
        Assert.Equal("<ul><li>a</li><li>&lt;</li></ul>",
            Text($"<ul>{items.Select(i => (Html)$"<li>{i}</li>")}</ul>"));
    }

    [Fact]
    public void Collections_of_anything_else_are_refused()
    {
        var items = new[] { "a" };
        Assert.Throws<InvalidOperationException>(() => Text($"{items}"));
        Assert.Throws<InvalidOperationException>(() => Text($"{items.Select(i => $"<li>{i}</li>")}"));
    }

    [Fact]
    public void Raw_markup_goes_in_unchanged()
    {
        var raw = Html.Raw("<hr>");
        Assert.Equal("<hr>", Text(raw));
        Assert.Equal("<div><hr></div>", Text($"<div>{raw}</div>"));
    }

    [Fact]
    public void Using_a_fragment_does_not_change_it()
    {
        Html part = $"a";
        Assert.Equal("aa", Text($"{part}{part}"));
        Assert.Equal("a", Text(part));
    }
}

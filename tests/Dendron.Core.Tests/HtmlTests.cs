using System.Globalization;
using Xunit;
using static Dendron.HtmlRendering;

namespace Dendron.Tests;

public class HtmlTests
{
    private const string Hostile = "\"'><script>&";
    private const string Encoded = "&quot;&#39;&gt;&lt;script&gt;&amp;";

    [Fact]
    public void Values_are_escaped_and_literals_are_not() =>
        Assert.Equal($"<p title=\"{Encoded}\">{Encoded}</p>", Html($"<p title=\"{Hostile}\">{Hostile}</p>").ToString());

    [Fact]
    public void Objects_and_characters_are_escaped()
    {
        object value = new Uri("http://example.com/?a=1&b=2");
        Assert.Equal("http://example.com/?a=1&amp;b=2 &lt;", Html($"{value} {'<'}").ToString());
    }

    [Fact]
    public void Numbers_and_dates_ignore_the_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("1.5 0.50 -3 2.25 2026-12-16",
                Html($"{1.5} {0.5:F2} {-3} {2.25m} {new DateOnly(2026, 12, 16):yyyy-MM-dd}").ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void A_very_long_number_format_still_works() =>
        Assert.Equal("1." + new string('0', 80), Html($"{1.0:F80}").ToString());

    [Fact]
    public void Null_adds_nothing() =>
        Assert.Equal("[]", Html($"[{(string?)null}{(int?)null}{(Html?)null}]").ToString());

    [Fact]
    public void Fragments_are_not_escaped_twice()
    {
        var inner = Html($"<b>{Hostile}</b>");
        Assert.Equal($"<i><b>{Encoded}</b></i>", Html($"<i>{inner}</i>").ToString());
    }

    [Fact]
    public void Collections_of_fragments_are_joined()
    {
        var items = new[] { "a", "<" };
        Assert.Equal("<ul><li>a</li><li>&lt;</li></ul>",
            Html($"<ul>{items.Select(i => Html($"<li>{i}</li>"))}</ul>").ToString());
    }

    [Fact]
    public void Collections_of_anything_else_are_refused()
    {
        var items = new[] { "a" };
        Assert.Throws<InvalidOperationException>(() => Html($"{items}"));
        Assert.Throws<InvalidOperationException>(() => Html($"{items.Select(i => $"<li>{i}</li>")}"));
    }

    [Fact]
    public void Raw_markup_goes_in_unchanged()
    {
        var raw = Html.Raw("<hr>");
        Assert.Equal("<hr>", raw.ToString());
        Assert.Equal("<div><hr></div>", Html($"<div>{raw}</div>").ToString());
    }

    [Fact]
    public void Using_a_fragment_does_not_change_it()
    {
        var part = Html($"a");
        Assert.Equal("aa", Html($"{part}{part}").ToString());
        Assert.Equal("a", part.ToString());
    }

    [Fact]
    public void A_conditional_needs_no_cast()
    {
        foreach (var done in new[] { true, false })
            Assert.Equal(done ? "<s>x&lt;</s>" : "x&lt;", (done ? Html($"<s>{"x<"}</s>") : Html($"{"x<"}")).ToString());
    }

    [Fact]
    public void Each_makes_one_piece_per_item_and_escapes_what_is_inserted()
    {
        var items = new[] { "a", Hostile };
        Assert.Equal($"<li>a</li><li>{Encoded}</li>", Html.Each(items, item => $"<li>{item}</li>").ToString());
    }

    [Fact]
    public void Each_can_pass_the_position_and_nest_in_a_larger_piece()
    {
        var items = new[] { "x", "y" };
        var list = Html($"<ul>{Html.Each(items, (item, i) => $"<li data-i=\"{i}\">{item}</li>")}</ul>");
        Assert.Equal("<ul><li data-i=\"0\">x</li><li data-i=\"1\">y</li></ul>", list.ToString());
    }

    [Fact]
    public void Each_takes_markup_made_elsewhere()
    {
        var items = new[] { 1, 2 };
        Assert.Equal("<b>1</b><b>2</b>", Html.Each(items, n => Html($"<b>{n}</b>")).ToString());
        Assert.Equal("<b>0:1</b><b>1:2</b>", Html.Each(items, (n, i) => Html($"<b>{i}:{n}</b>")).ToString());
    }

    [Fact]
    public void Each_of_nothing_is_empty() =>
        Assert.Equal("", Html.Each(Array.Empty<int>(), n => $"<li>{n}</li>").ToString());

    [Fact]
    public void Invariant_formats_without_the_culture_and_does_not_escape()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("translate(1.5 -2) a<b&c", Invariant($"translate({1.5} {-2}) {"a<b&c"}"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
        Assert.Equal("[]", Invariant($"[{(string?)null}]"));
    }

    [Fact]
    public void Plain_text_is_escaped_when_it_goes_into_markup() =>
        Assert.Equal("<path d=\"M 1 &lt; 2\"/>", Html($"<path d=\"{Invariant($"M {1} < {2}")}\"/>").ToString());
}

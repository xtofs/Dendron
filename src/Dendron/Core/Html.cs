using System.Text;

namespace Dendron;

/// <summary>
/// Markup that is safe to put into the page: finished, and unchangeable. Make it with
/// <see cref="HtmlRendering.Html"/>, which takes an interpolated string and escapes every value
/// in it, or with <see cref="Raw"/> for markup you wrote yourself.
/// </summary>
/// <remarks>
/// Values are escaped so that they are safe as element text and inside a quoted attribute, and are
/// formatted independently of the culture. Nothing else is promised: not for script, style, URLs,
/// event attributes or unquoted attributes. A nested <see cref="Html"/>, or a sequence of them,
/// goes into another one unchanged. Do not encode values first: that encodes them twice.
/// </remarks>
public sealed class Html
{
    private readonly string _markup;

    internal Html(string markup) => _markup = markup;

    /// <summary>Markup that is already safe. Nothing is escaped.</summary>
    public static Html Raw(string markup) => new(markup);

    /// <summary>
    /// One piece of markup per item, in order: <c>Html.Each(todos, t =&gt; $"&lt;li&gt;{t.Text}&lt;/li&gt;")</c>.
    /// The lambda is an interpolated string, so what it inserts is escaped, and it needs no cast.
    /// </summary>
    public static Html Each<T>(IEnumerable<T> items, Func<T, HtmlInterpolationHandler> template)
    {
        var all = new StringBuilder();
        foreach (var item in items) all.Append(template(item).ToStringAndClear());
        return new Html(all.ToString());
    }

    /// <summary>As above, and the template also gets the item's position, counted from 0.</summary>
    public static Html Each<T>(IEnumerable<T> items, Func<T, int, HtmlInterpolationHandler> template)
    {
        var all = new StringBuilder();
        var index = 0;
        foreach (var item in items) all.Append(template(item, index++).ToStringAndClear());
        return new Html(all.ToString());
    }

    /// <summary>For a template that returns markup that was made elsewhere.</summary>
    public static Html Each<T>(IEnumerable<T> items, Func<T, Html> template)
    {
        var all = new StringBuilder();
        foreach (var item in items) all.Append(template(item)._markup);
        return new Html(all.ToString());
    }

    /// <inheritdoc cref="Each{T}(IEnumerable{T}, Func{T, Html})"/>
    public static Html Each<T>(IEnumerable<T> items, Func<T, int, Html> template)
    {
        var all = new StringBuilder();
        var index = 0;
        foreach (var item in items) all.Append(template(item, index++)._markup);
        return new Html(all.ToString());
    }

    public override string ToString() => _markup;
}

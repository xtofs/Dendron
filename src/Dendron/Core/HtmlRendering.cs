namespace Dendron;

/// <summary>
/// Functions that make markup and plain text out of interpolated strings. Bring them in with
/// <c>using static Dendron.HtmlRendering;</c> and write <c>Html($"&lt;b&gt;{name}&lt;/b&gt;")</c>.
/// </summary>
public static class HtmlRendering
{
    /// <summary>
    /// Markup from an interpolated string. Every value in it is escaped, and numbers and dates are
    /// formatted independently of the culture. A conditional needs no cast:
    /// <c>done ? Html($"&lt;s&gt;{t}&lt;/s&gt;") : Html($"{t}")</c>.
    /// </summary>
    public static Html Html(HtmlInterpolationHandler markup) => new(markup.ToStringAndClear());

    /// <summary>
    /// Plain text from an interpolated string: numbers and dates are formatted independently of the
    /// culture, and nothing is escaped. For an attribute value that a helper returns, such as
    /// <c>Invariant($"translate({x} {y})")</c>. To put it into markup, interpolate it into
    /// <see cref="Html"/>, which escapes it.
    /// </summary>
    public static string Invariant(InvariantInterpolationHandler text) => text.ToStringAndClear();
}

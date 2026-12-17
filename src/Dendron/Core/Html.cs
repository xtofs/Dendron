using System.ComponentModel;
using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;

namespace Dendron;

/// <summary>
/// Markup, written as an interpolated string. Every value is escaped so that it is safe as
/// element text or inside a quoted attribute, and is formatted independently of the culture.
/// Nothing else is promised: not for script, style, URLs, event attributes or unquoted
/// attributes.
/// </summary>
/// <remarks>
/// The type is its own interpolated string handler, so <c>Html x = $"&lt;b&gt;{name}&lt;/b&gt;";</c>
/// needs no method call. The compiler calls the Append methods. A nested <see cref="Html"/>, or
/// a collection of them, goes in unchanged. Do not encode values first: that encodes them twice.
/// A conditional needs casts, <c>c ? (Html)$"a" : (Html)$"b"</c>.
/// </remarks>
[InterpolatedStringHandler]
public sealed class Html
{
    private readonly StringBuilder _text;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public Html(int literalLength, int formattedCount) =>
        _text = new StringBuilder(literalLength + formattedCount * 8);

    private Html(string text) => _text = new StringBuilder(text);

    /// <summary>Markup that is already safe. Nothing is escaped.</summary>
    public static Html Raw(string markup) => new(markup);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendLiteral(string literal) => _text.Append(literal);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendFormatted<T>(T value, string? format = null)
    {
        switch (value)
        {
            case null:
                break;
            case Html fragment: // already escaped when it was built
                _text.Append(fragment._text);
                break;
            case IEnumerable<Html> fragments:
                foreach (var each in fragments) _text.Append(each._text);
                break;
            case System.Collections.IEnumerable other and not string:
                // Would print the type's name: typically a Select that lacks its (Html) cast.
                throw new InvalidOperationException($"Cannot put {other.GetType().Name} into markup; make its items Html.");
            case ISpanFormattable number and (int or long or double or float or decimal):
                // Digits, signs and separators need no escaping.
                Span<char> buffer = stackalloc char[64];
                if (number.TryFormat(buffer, out var written, format, CultureInfo.InvariantCulture))
                    _text.Append(buffer[..written]);
                else
                    Encode(number.ToString(format, CultureInfo.InvariantCulture));
                break;
            case IFormattable formattable:
                Encode(formattable.ToString(format, CultureInfo.InvariantCulture));
                break;
            default:
                Encode(value.ToString());
                break;
        }
    }

    private void Encode(string? value) => _text.Append(WebUtility.HtmlEncode(value));

    public override string ToString() => _text.ToString();
}

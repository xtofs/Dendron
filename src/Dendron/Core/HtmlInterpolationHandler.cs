using System.ComponentModel;
using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;

namespace Dendron;

/// <summary>
/// What the compiler makes of <c>$"..."</c> where markup is expected, such as the argument of
/// <see cref="HtmlRendering.Html"/> or <see cref="DomElement.AppendHtml(HtmlInterpolationHandler)"/>.
/// It escapes every value. Applications do not use the type by name, and its methods are for the compiler.
/// </summary>
[InterpolatedStringHandler]
public struct HtmlInterpolationHandler
{
    private readonly StringBuilder _text;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public HtmlInterpolationHandler(int literalLength, int formattedCount) =>
        _text = new StringBuilder(literalLength + formattedCount * 8);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendLiteral(string literal) => _text.Append(literal);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendFormatted<T>(T value, string? format = null)
    {
        switch (value)
        {
            case null:
                break;
            case Html fragment: // already escaped when it was made
                _text.Append(fragment.ToString());
                break;
            case IEnumerable<Html> fragments:
                foreach (var each in fragments) _text.Append(each.ToString());
                break;
            case System.Collections.IEnumerable other and not string:
                // Would print the type's name: typically a Select whose items are strings.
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

    internal readonly string ToStringAndClear() => _text?.ToString() ?? "";
}

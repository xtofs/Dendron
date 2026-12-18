using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Dendron;

/// <summary>
/// What the compiler makes of <c>$"..."</c> where plain text is expected: an attribute value, an
/// input's value. Numbers and dates are formatted independently of the culture, and nothing is
/// escaped, because the text does not go through HTML. Applications do not use the type by name.
/// </summary>
[InterpolatedStringHandler]
public struct InvariantInterpolationHandler
{
    private readonly StringBuilder _text;

    [EditorBrowsable(EditorBrowsableState.Never)]
    public InvariantInterpolationHandler(int literalLength, int formattedCount) =>
        _text = new StringBuilder(literalLength + formattedCount * 8);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendLiteral(string literal) => _text.Append(literal);

    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendFormatted<T>(T value, string? format = null) =>
        _text.Append(value switch
        {
            null => "",
            IFormattable formattable => formattable.ToString(format, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        });

    internal readonly string ToStringAndClear() => _text?.ToString() ?? "";
}

using System.Globalization;
using Tessera.Core.Values;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Padding;

namespace Tessera.Css;

public static class CssWidthParser
{
    public static bool TryParse(string? input, out LengthValue width)
    {
        width = LengthValue.Auto;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input.Trim();
        if (trimmed.Equals("auto", StringComparison.OrdinalIgnoreCase))
            return true;

        if (TryParseCompactLength(trimmed.AsSpan(), out var compactLength))
        {
            width = compactLength;
            return true;
        }

        var stream = new CssTokenStream(CssValueLexer.Tokenize(trimmed));
        if (!new PaddingValueNode().TryMatch(stream, out var length) || stream.Peek().Type != CssTokenType.EOF)
            return false;
        if (length.Unit.TryGetUnit(out var unit) && unit is not ("px" or "em" or "rem"))
            return false;

        width = length;
        return true;
    }

    private static bool TryParseCompactLength(ReadOnlySpan<char> text, out LengthValue width)
    {
        width = default;
        int unitStart = text.IndexOfAnyExcept("0123456789.");
        if (unitStart < 0) unitStart = text.Length;
        if (!double.TryParse(text[..unitStart], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value))
            return false;

        var unit = text[unitStart..];
        if (unit.IsEmpty)
            width = LengthValue.FromCells((int)value);
        else if (unit.SequenceEqual("%"))
            width = LengthValue.FromPercentage(value);
        else if (unit.Equals("px", StringComparison.OrdinalIgnoreCase))
            width = LengthValue.FromUnits("px", value);
        else if (unit.Equals("em", StringComparison.OrdinalIgnoreCase))
            width = LengthValue.FromUnits("em", value);
        else if (unit.Equals("rem", StringComparison.OrdinalIgnoreCase))
            width = LengthValue.FromUnits("rem", value);
        else
            return false;

        return true;
    }
}

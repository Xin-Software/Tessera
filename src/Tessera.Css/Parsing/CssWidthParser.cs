using System.Globalization;
using Tessera.Core.Values;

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

        return false;
    }

    private static bool TryParseCompactLength(ReadOnlySpan<char> text, out LengthValue width)
    {
        width = default;
        int unitStart = text.IndexOfAnyExcept("0123456789.");
        if (unitStart < 0) unitStart = text.Length;
        if (!double.TryParse(text[..unitStart], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value)
            || !double.IsFinite(value))
            return false;

        var unit = text[unitStart..];
        if (unit.IsEmpty)
        {
            if (Math.Truncate(value) > int.MaxValue)
                return false;
            width = LengthValue.FromCells((int)value);
        }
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

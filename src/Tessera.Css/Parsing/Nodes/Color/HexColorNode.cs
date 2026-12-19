using System.Globalization;
using System.Text;
using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Color;

public sealed class HexColorNode : ICssParsingNode<RgbaColor>
{
    public bool TryMatch(CssTokenStream stream, out RgbaColor result)
    {
        var mark = stream.Mark();

        if (!stream.Match(CssTokenType.Delim, out var hash) || hash.Value != "#")
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        // Our lexer tokenizes digits and letters separately (Number vs Ident), so a value like
        // #00ff00 may arrive as multiple tokens. Concatenate contiguous Ident/Number tokens.
        var sb = new StringBuilder(capacity: 8);
        while (true)
        {
            var token = stream.Peek();
            if (token.Type != CssTokenType.Ident && token.Type != CssTokenType.Number)
                break;

            if (sb.Length + token.Value.Length > 8)
            {
                stream.Reset(mark);
                result = default;
                return false;
            }

            stream.Consume();
            sb.Append(token.Value);
        }

        if (sb.Length == 0)
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        var hex = sb.ToString().AsSpan();

        if (!TryParseHex(hex, out var color))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        result = color;
        return true;
    }

    internal static bool TryParseHex(ReadOnlySpan<char> hex, out RgbaColor color)
    {
        // #rgb / #rgba
        if (hex.Length is 3 or 4)
        {
            if (!TryHexNibble(hex[0], out var r) ||
                !TryHexNibble(hex[1], out var g) ||
                !TryHexNibble(hex[2], out var b))
            {
                color = default;
                return false;
            }

            byte a = 255;

            if (hex.Length == 4)
            {
                if (!TryHexNibble(hex[3], out a))
                {
                    color = default;
                    return false;
                }

                a = (byte)((a << 4) | a);
            }

            r = (byte)((r << 4) | r);
            g = (byte)((g << 4) | g);
            b = (byte)((b << 4) | b);

            color = new RgbaColor(r, g, b, a);
            return true;
        }

        // #rrggbb / #rrggbbaa
        if (hex.Length is 6 or 8)
        {
            if (!byte.TryParse(hex.Slice(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) ||
                !byte.TryParse(hex.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) ||
                !byte.TryParse(hex.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                color = default;
                return false;
            }

            byte a = 255;

            if (hex.Length == 8)
            {
                if (!byte.TryParse(hex.Slice(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a))
                {
                    color = default;
                    return false;
                }
            }

            color = new RgbaColor(r, g, b, a);
            return true;
        }

        color = default;
        return false;
    }

    private static bool TryHexNibble(char c, out byte value)
    {
        switch (c)
        {
            case >= '0' and <= '9':
                value = (byte)(c - '0');
                return true;
            case >= 'a' and <= 'f':
                value = (byte)(c - 'a' + 10);
                return true;
            case >= 'A' and <= 'F':
                value = (byte)(c - 'A' + 10);
                return true;
        }

        value = 0;
        return false;
    }
}
using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Color;
using Tessera.Css.Models;

namespace Tessera.Css.Parsing;

public static class CssColorParser
{
    public static bool TryParse(string? input, out RgbaColor color)
        => TryParse(input, varResolver: null, out color);

    public static bool TryParse(string? input, Func<string, string?>? varResolver, out RgbaColor color)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            color = default;
            return false;
        }

        return TryParseInternal(input, varResolver, depth: 0, out color);
    }

    internal static bool TryParseInternal(string input, Func<string, string?>? varResolver, int depth, out RgbaColor color)
    {
        // Prevent pathological self-referential var() chains.
        if (depth > 16)
        {
            color = default;
            return false;
        }

        var text = StripImportant(input);
        if (TryParseLiteral(text, out color))
            return true;

        var tokens = CssValueLexer.Tokenize(text);
        var stream = new CssTokenStream(tokens);
        var node = new ColorNode(varResolver, depth);

        if (node.TryMatch(stream, out color) && stream.Peek().Type == CssTokenType.EOF)
            return true;
        color = default;
        return false;
    }

    private static bool TryParseLiteral(string text, out RgbaColor color)
    {
        if (!text.StartsWith('#'))
            return NamedColorNode.TryParse(text, out color);

        var hex = text.AsSpan(1);
        if (hex.IndexOfAnyExcept("0123456789abcdefABCDEF") < 0)
            return HexColorNode.TryParseHex(hex, out color);

        color = default;
        return false;
    }

    private static string StripImportant(string input)
    {
        var trimmed = input.Trim();
        const string important = "!important";
        return trimmed.EndsWith(important, StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^important.Length].TrimEnd() : trimmed;
    }
}
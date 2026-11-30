using Tessera.Core.Values;
using Tessera.Core.BoxModel;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Border;

namespace Tessera.Css;

public static class CssBorderParser
{
    /// <summary>
    /// Parses the border shorthand property.
    /// Examples: "1px solid red", "2 dashed", "solid"
    /// </summary>
    public static bool TryParse(string? value, out Border result)
    {
        result = Border.None;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var tokens = CssValueLexer.Tokenize(value);
        var stream = new CssTokenStream(tokens);
        var node = new BorderNode();

        return node.TryMatch(stream, out result);
    }

    /// <summary>
    /// Parses individual border width values (e.g., border-top-width, border-left-width).
    /// Examples: "1", "2px", "thin", "medium", "thick", "5%"
    /// </summary>
    public static LengthValue? TryParseWidth(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var tokens = CssValueLexer.Tokenize(value);
        var stream = new CssTokenStream(tokens);
        var node = new BorderWidthValueNode();

        return node.TryMatch(stream, out var result) ? result : null;
    }

    /// <summary>
    /// Parses individual border style values (e.g., border-top-style).
    /// Examples: "solid", "dashed", "dotted", "double", "none"
    /// </summary>
    public static BorderStyle? TryParseStyle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var tokens = CssValueLexer.Tokenize(value);
        var stream = new CssTokenStream(tokens);
        var node = new BorderStyleValueNode();

        return node.TryMatch(stream, out var result) ? result : null;
    }
}

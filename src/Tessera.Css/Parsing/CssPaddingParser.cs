using Tessera.Core.Values;
using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Padding;

namespace Tessera.Css;

public static class CssPaddingParser
{
    /// <summary>
    /// Parses CSS padding shorthand property.
    /// Supports formats:
    /// - "10px" -> all sides
    /// - "10px 5px" -> vertical, horizontal
    /// - "10px 5px 15px" -> top, horizontal, bottom
    /// - "10px 5px 15px 20px" -> top, right, bottom, left
    /// Named units are preserved for conversion during layout.
    /// Percentage values are supported.
    /// </summary>
    public static bool TryParse(string? input, out Padding padding)
    {
        padding = Padding.None;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var tokens = CssValueLexer.Tokenize(input.Trim());
        var stream = new CssTokenStream(tokens);
        var node = new PaddingNode();

        if (!node.TryMatch(stream, out var parsed) || stream.Peek().Type != CssTokenType.EOF)
            return false;

        padding = parsed;
        return true;
    }

    /// <summary>
    /// Parses an individual padding property (padding-top, padding-right, etc.)
    /// Returns null if parsing fails.
    /// </summary>
    public static LengthValue? TryParseIndividual(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var tokens = CssValueLexer.Tokenize(input.Trim());
        var stream = new CssTokenStream(tokens);
        var node = new PaddingValueNode();

        return node.TryMatch(stream, out var value) && stream.Peek().Type == CssTokenType.EOF
            ? value : null;
    }
}

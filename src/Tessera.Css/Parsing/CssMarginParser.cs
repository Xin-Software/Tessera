using Tessera.Core.Values;
using Tessera.Core.BoxModel;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Margin;

namespace Tessera.Css;

public static class CssMarginParser
{
    /// <summary>
    /// Parses CSS margin shorthand property.
    /// Supports formats:
    /// - "10px" -> all sides
    /// - "10px 5px" -> vertical, horizontal
    /// - "10px 5px 15px" -> top, horizontal, bottom
    /// - "10px 5px 15px 20px" -> top, right, bottom, left
    /// Named units are preserved for conversion during layout.
    /// Percentage values are supported.
    /// "auto" is preserved as LengthValue.Auto.
    /// </summary>
    public static bool TryParse(string? input, out Margin margin)
    {
        margin = Margin.None;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var tokens = CssValueLexer.Tokenize(input.Trim());
        var stream = new CssTokenStream(tokens);
        var node = new MarginNode();

        if (!node.TryMatch(stream, out var parsed) || stream.Peek().Type != CssTokenType.EOF)
            return false;

        margin = parsed;
        return true;
    }

    /// <summary>
    /// Parses an individual margin property (margin-top, margin-right, etc.)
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
        var node = new MarginValueNode();

        return node.TryMatch(stream, out var value) && stream.Peek().Type == CssTokenType.EOF
            ? value : null;
    }
}

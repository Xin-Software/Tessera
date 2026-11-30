using Tessera.Core.Values;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Grid;

namespace Tessera.Css.Parsing;

public static class CssGapParser
{
    public static bool TryParse(string? input, out GridGap gap)
    {
        gap = GridGap.None;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var stream = new CssTokenStream(CssValueLexer.Tokenize(input.Trim()));
        if (!new GapNode().TryMatch(stream, out var parsed) || stream.Peek().Type != CssTokenType.EOF)
            return false;
        gap = parsed;
        return true;
    }

    public static LengthValue? TryParseIndividual(string? input)
    {
        var stream = new CssTokenStream(CssValueLexer.Tokenize(input?.Trim() ?? ""));
        return new GapValueNode().TryMatch(stream, out var length) && stream.Peek().Type == CssTokenType.EOF
            ? length : null;
    }
}

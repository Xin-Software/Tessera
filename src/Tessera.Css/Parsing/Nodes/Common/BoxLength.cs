using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Common;

/// <summary>
/// Matches one numeric box length. The surrounding grammar owns keywords and trailing tokens.
/// </summary>
internal static class BoxLength
{
    private static readonly NumberNode Number = new();

    internal static bool TryMatchAfterWhitespace(CssTokenStream stream, out LengthValue result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();

        if (TryMatch(stream, out result))
            return true;

        stream.Reset(mark);
        return false;
    }

    internal static bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        var mark = stream.Mark();
        result = LengthValue.None;
        if (!Number.TryMatch(stream, out var number))
            return false;

        var suffix = stream.Peek();
        if (suffix.Type == CssTokenType.Delim && suffix.Value == "%")
        {
            stream.Consume();
            result = LengthValue.FromPercentage(number);
        }
        else if (suffix.Type == CssTokenType.Ident && !string.IsNullOrEmpty(suffix.Value))
        {
            stream.Consume();
            result = LengthValue.FromUnits(suffix.Value.ToLowerInvariant(), number);
        }
        else
        {
            // Only unitless values must fit in a cell count.
            if (Math.Truncate(number) > int.MaxValue)
            {
                stream.Reset(mark);
                return false;
            }

            result = LengthValue.FromCells((int)number);
        }

        return true;
    }
}

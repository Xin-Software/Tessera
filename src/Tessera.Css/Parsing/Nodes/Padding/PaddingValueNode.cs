using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Padding;

/// <summary>
/// Parses a single padding value: number with optional unit (px, em, %, etc.)
/// </summary>
public sealed class PaddingValueNode : ICssParsingNode<LengthValue>
{
    private readonly NumberNode _numberNode = new();

    public bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        var mark = stream.Mark();
        result = LengthValue.FromCells(0);

        stream.SkipWhitespace();

        // Parse the number
        if (!_numberNode.TryMatch(stream, out var number))
        {
            stream.Reset(mark);
            return false;
        }

        // Check for unit
        var token = stream.Peek();

        if (token.Type == CssTokenType.Delim && token.Value == "%")
        {
            stream.Consume();
            result = LengthValue.FromPercentage(number);
            return true;
        }

        if (token.Type == CssTokenType.Ident)
        {
            var unit = token.Value?.ToLowerInvariant();

            if (!string.IsNullOrEmpty(unit))
            {
                stream.Consume();
                result = LengthValue.FromUnits(unit, number);
                return true;
            }
        }

        // No units - infer as cells
        if (Math.Truncate(number) > int.MaxValue)
        {
            stream.Reset(mark);
            result = LengthValue.FromCells(0);
            return false;
        }

        result = LengthValue.FromCells((int)number);
        return true;
    }
}

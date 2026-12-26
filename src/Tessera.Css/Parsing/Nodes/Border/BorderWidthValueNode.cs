using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Border;

/// <summary>
/// Parses a single border width value (e.g., "1", "2%", "thin", "medium", "thick").
/// </summary>
public sealed class BorderWidthValueNode : ICssParsingNode<LengthValue>
{
    private readonly NumberNode _numberNode = new();

    public bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        var mark = stream.Mark();
        result = default;

        var token = stream.Peek();

        // Handle named widths
        if (token.Type == CssTokenType.Ident)
        {
            LengthValue? width = token.Value?.ToLowerInvariant() switch
            {
                "thin" => LengthValue.FromCells(1),
                "medium" => LengthValue.FromCells(2),
                "thick" => LengthValue.FromCells(3),
                _ => null
            };

            if (width is null) return false;
            stream.Consume();
            result = width.Value;
            return true;
        }

        // Handle numeric values with units
        if (!_numberNode.TryMatch(stream, out var number))
        {
            stream.Reset(mark);
            return false;
        }


        // Check for unit
        token = stream.Peek();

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
            result = default;
            return false;
        }

        result = LengthValue.FromCells((int)number);
        return true;
    }
}

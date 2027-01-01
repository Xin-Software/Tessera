using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Border;

/// <summary>
/// Parses a single border width value (e.g., "1", "2%", "thin", "medium", "thick").
/// </summary>
public sealed class BorderWidthValueNode : ICssParsingNode<LengthValue>
{
    public bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        var token = stream.Peek();
        if (token.Type != CssTokenType.Ident)
            return BoxLength.TryMatch(stream, out result);

        LengthValue? width = token.Value?.ToLowerInvariant() switch
        {
            "thin" => LengthValue.FromCells(1),
            "medium" => LengthValue.FromCells(2),
            "thick" => LengthValue.FromCells(3),
            _ => null
        };

        result = width.GetValueOrDefault();
        if (width is null)
            return false;

        stream.Consume();
        return true;
    }
}

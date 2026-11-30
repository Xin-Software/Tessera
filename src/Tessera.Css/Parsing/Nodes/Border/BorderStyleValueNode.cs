using Tessera.Core.BoxModel;

namespace Tessera.Css.Models.Nodes.Border;

/// <summary>
/// Parses border style value (e.g., "solid", "dashed", "dotted", "double", "none").
/// </summary>
public sealed class BorderStyleValueNode : ICssParsingNode<BorderStyle>
{
    public bool TryMatch(CssTokenStream stream, out BorderStyle result)
    {
        var token = stream.Peek();

        if (token.Type == CssTokenType.Ident)
        {
            var style = token.Value?.ToLowerInvariant() switch
            {
                "none" => BorderStyle.None,
                "solid" => BorderStyle.Solid,
                "dashed" => BorderStyle.Dashed,
                "dotted" => BorderStyle.Dotted,
                "double" => BorderStyle.Double,
                _ => (BorderStyle?)null
            };

            if (style.HasValue)
            {
                stream.Consume();
                result = style.Value;
                return true;
            }
        }

        result = default;
        return false;
    }
}

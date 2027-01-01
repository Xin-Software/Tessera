using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Margin;

/// <summary>
/// Parses a single margin value: number with optional unit (px, em, %, etc.) or "auto".
/// </summary>
public sealed class MarginValueNode : ICssParsingNode<LengthValue>
{
    public bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();

        var token = stream.Peek();
        if (token.Type == CssTokenType.Ident &&
            token.Value.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            stream.Consume();
            result = LengthValue.Auto;
            return true;
        }

        if (BoxLength.TryMatch(stream, out result))
            return true;

        stream.Reset(mark);
        return false;
    }
}

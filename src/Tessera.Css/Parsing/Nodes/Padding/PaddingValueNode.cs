using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Padding;

/// <summary>
/// Parses a single padding value: number with optional unit (px, em, %, etc.)
/// </summary>
public sealed class PaddingValueNode : ICssParsingNode<LengthValue>
{
    public bool TryMatch(CssTokenStream stream, out LengthValue result)
        => BoxLength.TryMatchAfterWhitespace(stream, out result);
}

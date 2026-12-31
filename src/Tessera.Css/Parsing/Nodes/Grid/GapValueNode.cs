using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Grid;

/// <summary>
/// Parses a single gap value: number with optional unit (px, em, etc.)
/// Preserves units for conversion on the layout axis.
/// </summary>
public sealed class GapValueNode : ICssParsingNode<LengthValue>
{
    public bool TryMatch(CssTokenStream stream, out LengthValue result)
        => BoxLength.TryMatchAfterWhitespace(stream, out result);
}

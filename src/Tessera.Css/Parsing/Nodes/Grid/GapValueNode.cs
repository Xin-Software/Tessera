using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Grid;

/// <summary>
/// Parses a single gap value: number with optional unit (px, em, etc.)
/// Preserves units for conversion on the layout axis.
/// </summary>
public sealed class GapValueNode : ICssParsingNode<LengthValue>
{
    private readonly Padding.PaddingValueNode _length = new();

    public bool TryMatch(CssTokenStream stream, out LengthValue result)
    {
        return _length.TryMatch(stream, out result);
    }
}

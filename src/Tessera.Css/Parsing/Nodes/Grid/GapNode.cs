using Tessera.Core;
using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Grid;

/// <summary>
/// Parses CSS gap shorthand property.
/// Supports: "10px" (both gaps), "10px 5px" (row gap, column gap)
/// </summary>
public sealed class GapNode : ICssParsingNode<GridGap>
{
    private readonly GapValueNode _valueNode = new();

    public bool TryMatch(CssTokenStream stream, out GridGap result)
    {
        result = GridGap.None;
        
        var mark = stream.Mark();
        stream.SkipWhitespace();

        // Parse first value
        if (!_valueNode.TryMatch(stream, out var firstValue))
        {
            stream.Reset(mark);
            return false;
        }

        stream.SkipWhitespace();

        // Try to parse second value
        if (_valueNode.TryMatch(stream, out var secondValue))
        {
            // Two values: row gap, column gap
            result = new GridGap(firstValue, secondValue);
            return true;
        }

        // One value: same for both
        result = GridGap.All(firstValue);
        return true;
    }
}

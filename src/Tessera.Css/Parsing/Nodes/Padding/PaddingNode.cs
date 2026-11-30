using Tessera.Core.Values;
using PaddingType = Tessera.Core.BoxModel.Padding;

namespace Tessera.Css.Models.Nodes.Padding;

/// <summary>
/// Parses CSS padding shorthand property
/// Supports: "10px", "10px 5px", "10px 5px 15px", "10px 5px 15px 20px"
/// </summary>
public sealed class PaddingNode : ICssParsingNode<PaddingType>
{
    private readonly PaddingValueNode _valueNode = new();

    public bool TryMatch(CssTokenStream stream, out PaddingType result)
    {
        result = PaddingType.None;
        
        var mark = stream.Mark();
        stream.SkipWhitespace();

        var values = new List<LengthValue>();

        // Parse up to 4 values
        while (values.Count < 4)
        {
            if (!_valueNode.TryMatch(stream, out var value))
            {
                break;
            }

            values.Add(value);
            stream.SkipWhitespace();
        }

        if (values.Count == 0)
        {
            stream.Reset(mark);
            return false;
        }

        // Apply CSS padding shorthand rules
        result = values.Count switch
        {
            1 => PaddingType.FromSides(values[0], values[0], values[0], values[0]), // all
            2 => PaddingType.FromSides(values[0], values[1], values[0], values[1]), // vertical, horizontal
            3 => PaddingType.FromSides(values[0], values[1], values[2], values[1]), // top, horizontal, bottom
            4 => PaddingType.FromSides(values[0], values[1], values[2], values[3]), // top, right, bottom, left
            _ => PaddingType.None
        };

        return true;
    }
}

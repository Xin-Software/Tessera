using Tessera.Core.Values;
using MarginType = Tessera.Core.BoxModel.Margin;

namespace Tessera.Css.Models.Nodes.Margin;

/// <summary>
/// Parses CSS margin shorthand property.
/// Supports: "10px", "10px 5px", "10px 5px 15px", "10px 5px 15px 20px".
/// </summary>
public sealed class MarginNode : ICssParsingNode<MarginType>
{
    private readonly MarginValueNode _valueNode = new();

    public bool TryMatch(CssTokenStream stream, out MarginType result)
    {
        result = MarginType.None;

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

        result = values.Count switch
        {
            1 => MarginType.FromSides(values[0], values[0], values[0], values[0]), // all
            2 => MarginType.FromSides(values[0], values[1], values[0], values[1]), // vertical, horizontal
            3 => MarginType.FromSides(values[0], values[1], values[2], values[1]), // top, horizontal, bottom
            4 => MarginType.FromSides(values[0], values[1], values[2], values[3]), // top, right, bottom, left
            _ => MarginType.None
        };

        return true;
    }
}

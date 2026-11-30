using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Color;
using BorderType = Tessera.Core.BoxModel.Border;

namespace Tessera.Css.Models.Nodes.Border;

/// <summary>
/// Parses the border shorthand property (width, style, color in any order).
/// Examples: "1px solid red", "solid", "2 dashed", "dotted #ff0000"
/// </summary>
public sealed class BorderNode : ICssParsingNode<BorderType>
{
    private readonly BorderWidthValueNode _widthNode = new();
    private readonly BorderStyleValueNode _styleNode = new();
    private readonly ColorNode _colorNode = new();

    public bool TryMatch(CssTokenStream stream, out BorderType result)
    {
        var mark = stream.Mark();

        var widths = new List<LengthValue>(capacity: 4);
        BorderStyle? style = null;
        RgbaColor? color = null;

        // Parse up to: 4 widths + style + color (in any order).
        for (int i = 0; i < 6; i++)
        {
            stream.SkipWhitespace();
            
            var peek = stream.Peek();
            if (peek.Type == CssTokenType.EOF)
                break;

            // Try width
            if (widths.Count < 4 && _widthNode.TryMatch(stream, out var w))
            {
                widths.Add(w);
                continue;
            }

            // Try style
            if (!style.HasValue && _styleNode.TryMatch(stream, out var s))
            {
                style = s;
                continue;
            }

            // Try color
            if (!color.HasValue && _colorNode.TryMatch(stream, out var c))
            {
                color = c;
                continue;
            }

            // No match, stop parsing
            break;
        }

        // Must have at least one component
        if (widths.Count == 0 && !style.HasValue && !color.HasValue)
        {
            stream.Reset(mark);
            result = BorderType.None;
            return false;
        }

        // Build border with defaults.
        var finalStyle = style ?? BorderStyle.Solid;
        var finalColor = color;

        result = widths.Count switch
        {
            0 => BorderType.Uniform(
                LengthValue.FromCells(1),
                finalStyle,
                finalColor),
            1 => BorderType.Uniform(
                widths[0],
                finalStyle,
                finalColor),
            2 => BorderType.FromSides(
                widths[0],
                widths[1],
                widths[0],
                widths[1],
                finalStyle,
                finalColor),
            3 => BorderType.FromSides(
                widths[0],
                widths[1],
                widths[2],
                widths[1],
                finalStyle,
                finalColor),
            _ => BorderType.FromSides(
                widths[0],
                widths[1],
                widths[2],
                widths[3],
                finalStyle,
                finalColor),
        };

        return true;
    }
}

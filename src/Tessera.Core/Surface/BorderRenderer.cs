using System.Text;
using Tessera.Core.BoxModel;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Surface;

[Obsolete("Use renderable nodes and INodeRenderer implementations instead.")]
public static class BorderRenderer
{
    public static void DrawBorder(
        CellBuffer buffer,
        Border border,
        int availableWidth,
        int availableHeight,
        IUnitConverter unitConverter,
        int x,
        int y,
        int width,
        int height)
    {
        var insets = border.Resolve(availableWidth, availableHeight, unitConverter);
        var visualThickness = border.GetVisualThickness(availableWidth, availableHeight, unitConverter);
        var color = border.Color;

        var hasTop = insets.Top > 0;
        var hasRight = insets.Right > 0;
        var hasBottom = insets.Bottom > 0;
        var hasLeft = insets.Left > 0;

        if (!hasTop && !hasRight && !hasBottom && !hasLeft)
            return;

        // Determine average visual thickness across the sides that exist.
        var thicknessSum = 0;
        var thicknessCount = 0;
        if (hasTop) { thicknessSum += visualThickness.Top; thicknessCount++; }
        if (hasRight) { thicknessSum += visualThickness.Right; thicknessCount++; }
        if (hasBottom) { thicknessSum += visualThickness.Bottom; thicknessCount++; }
        if (hasLeft) { thicknessSum += visualThickness.Left; thicknessCount++; }
        var avgThickness = thicknessCount == 0 ? 0.0 : (double)thicknessSum / thicknessCount;

        // Choose border characters based on style and thickness
        var (topChar, bottomChar, leftChar, rightChar, topLeft, topRight, bottomLeft, bottomRight) = border.Style switch
        {
            BorderStyle.Solid => GetSolidBorderChars(avgThickness),
            BorderStyle.Dashed => GetDashedBorderChars(avgThickness),
            BorderStyle.Dotted => ('·', '·', '·', '·', '·', '·', '·', '·'),
            BorderStyle.Double => ('═', '═', '║', '║', '╔', '╗', '╚', '╝'),
            _ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ')
        };

        // Always draw a single-cell border, regardless of specified thickness.
        // The visual thickness is conveyed through character choice.

        // Draw top / bottom (excluding corners; corners handled last)
        if (hasTop)
        {
            var topY = y;
            if (topY >= 0 && topY < buffer.Height)
            {
                for (var col = 1; col < width - 1; col++)
                {
                    var px = x + col;
                    if (px < 0 || px >= buffer.Width) continue;
                    var existing = buffer[px, topY];
                    buffer[px, topY] = new Cell(new Rune(topChar), color, existing.Background, TextStyle.None);
                }
            }
        }

        if (hasBottom)
        {
            var bottomY = y + height - 1;
            if (bottomY >= 0 && bottomY < buffer.Height)
            {
                for (var col = 1; col < width - 1; col++)
                {
                    var px = x + col;
                    if (px < 0 || px >= buffer.Width) continue;
                    var existing = buffer[px, bottomY];
                    buffer[px, bottomY] = new Cell(new Rune(bottomChar), color, existing.Background, TextStyle.None);
                }
            }
        }

        // Draw left / right (excluding corners)
        if (hasLeft)
        {
            var leftX = x;
            if (leftX >= 0 && leftX < buffer.Width)
            {
                for (var row = 1; row < height - 1; row++)
                {
                    var py = y + row;
                    if (py < 0 || py >= buffer.Height) continue;
                    var existing = buffer[leftX, py];
                    buffer[leftX, py] = new Cell(new Rune(leftChar), color, existing.Background, TextStyle.None);
                }
            }
        }

        if (hasRight)
        {
            var rightX = x + width - 1;
            if (rightX >= 0 && rightX < buffer.Width)
            {
                for (var row = 1; row < height - 1; row++)
                {
                    var py = y + row;
                    if (py < 0 || py >= buffer.Height) continue;
                    var existing = buffer[rightX, py];
                    buffer[rightX, py] = new Cell(new Rune(rightChar), color, existing.Background, TextStyle.None);
                }
            }
        }

        // Corners (choose a corner char only when both adjacent sides exist)
        void SetCorner(int cx, int cy, char c)
        {
            if (cx < 0 || cx >= buffer.Width || cy < 0 || cy >= buffer.Height) return;
            var existing = buffer[cx, cy];
            buffer[cx, cy] = new Cell(new Rune(c), color, existing.Background, TextStyle.None);
        }

        var topYCorner = y;
        var bottomYCorner = y + height - 1;
        var leftXCorner = x;
        var rightXCorner = x + width - 1;

        if (width >= 1 && height >= 1)
        {
            if (hasTop || hasLeft)
            {
                var c = (hasTop && hasLeft) ? topLeft : (hasTop ? topChar : leftChar);
                SetCorner(leftXCorner, topYCorner, c);
            }

            if (hasTop || hasRight)
            {
                var c = (hasTop && hasRight) ? topRight : (hasTop ? topChar : rightChar);
                SetCorner(rightXCorner, topYCorner, c);
            }

            if (hasBottom || hasLeft)
            {
                var c = (hasBottom && hasLeft) ? bottomLeft : (hasBottom ? bottomChar : leftChar);
                SetCorner(leftXCorner, bottomYCorner, c);
            }

            if (hasBottom || hasRight)
            {
                var c = (hasBottom && hasRight) ? bottomRight : (hasBottom ? bottomChar : rightChar);
                SetCorner(rightXCorner, bottomYCorner, c);
            }
        }
    }

    private static (char top, char bottom, char left, char right, char topLeft, char topRight, char bottomLeft, char bottomRight) GetSolidBorderChars(double thickness)
        => thickness switch
        {
            // (top, bottom, left, right, topLeft, topRight, bottomLeft, bottomRight)
            >= 8.0 => ('█', '█', '█', '█', '█', '█', '█', '█'),
            >= 4.0 => ('▀', '▄', '▌', '▐', '▛', '▜', '▙', '▟'),
            >= 2.0 => ('━', '━', '┃', '┃', '┏', '┓', '┗', '┛'),
            >= 1.0 => ('─', '─', '│', '│', '┌', '┐', '└', '┘'),
            _ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ')
        };

    private static (char top, char bottom, char left, char right, char topLeft, char topRight, char bottomLeft, char bottomRight) GetDashedBorderChars(double thickness)
        => thickness switch
        {
            >= 4.0 => ('▘', '▗', '▘', '▗', '▘', '▚', '▚', '▗'),
            >= 2.0 => ('╍', '╍', '╏', '╏', '┏', '┓', '┗', '┛'),
            >= 1.0 => ('╌', '╌', '╎', '╎', '┌', '┐', '└', '┘'),
            _ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' '),
        };
}

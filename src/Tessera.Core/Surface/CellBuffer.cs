using System.Text;
using Tessera.Core.Geometry;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Surface;

public sealed class CellBuffer
{
    private readonly Cell[,] _cells;

    public int Width { get; }
    public int Height { get; }

    public CellBuffer(int width, int height, RgbaColor? backgroundColor = null)
    {
        Width = width;
        Height = height;
        _cells = new Cell[width, height];

        Clear(backgroundColor);
    }

    /// <summary>
    /// Creates a buffer filled with NoChange sentinel cells for differential rendering.
    /// </summary>
    public static CellBuffer CreateNoChangeBuffer(int width, int height)
    {
        var buffer = new CellBuffer(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                buffer[x, y] = Cell.NoChange;
            }
        }
        return buffer;
    }

    public Cell this[int x, int y]
    {
        get => _cells[x, y];
        set => _cells[x, y] = value;
    }

    public void Clear(RgbaColor? backgroundColor = null)
    {
        if (backgroundColor.HasValue)
        {
            var bg = backgroundColor.Value;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    _cells[x, y] = new Cell(
                        new Rune(' '),
                        null,
                        bg,
                        TextStyle.None);
                }
            }
        }
        else
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    _cells[x, y] = Cell.Empty;
                }
            }
        }
    }

    public void ClearRegion(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        var left = Math.Max(0, x);
        var top = Math.Max(0, y);
        var right = Math.Min(Width, x + width);
        var bottom = Math.Min(Height, y + height);

        for (var row = top; row < bottom; row++)
        {
            for (var col = left; col < right; col++)
            {
                _cells[col, row] = Cell.Empty;
            }
        }
    }

    public void ClearRegion(Rectangle region)
        => ClearRegion(region.X, region.Y, region.Width, region.Height);

    public void Write(
        int x, 
        int y, 
        string text, 
        RgbaColor? fg, 
        RgbaColor? bg, 
        TextStyle style = TextStyle.None)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (!IsInsideBuffer(x, y))
            return;

        var offset = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var v = rune.Value;

            // Failsafe: don't allow line-breaking/control characters to enter the buffer via Write().
            // Downstream renderers may handle these, but the buffer should remain safe-by-default.
            if (v is '\n' or '\r' or 0x0085 or 0x2028 or 0x2029)
                break;

            // Replace ASCII/C1 control characters (incl ESC) with a space.
            var safeRune = (v < 0x20) || (v == 0x7F) || (v >= 0x80 && v < 0xA0)
                ? new Rune(' ')
                : rune;

            var dx = x + offset;
            offset++;

            if (!IsInsideBuffer(dx, y))
                continue;

            _cells[dx, y] = new Cell(safeRune, fg, bg, style);
        }
    }

    public void FillBackground(
        int x,
        int y,
        int width,
        int height,
        RgbaColor bg)
    {
        for (var row = 0; row < height; row++)
        {
            var dy = y + row;
            if (dy < 0 || dy >= Height)
                continue;

            for (var col = 0; col < width; col++)
            {
                var dx = x + col;
                if (dx < 0 || dx >= Width)
                    continue;

                var existingCell = _cells[dx, dy];
                _cells[dx, dy] = existingCell with { Background = bg };
            }
        }
    }

    public void Blit(
        CellBuffer source,
        int destX,
        int destY)
    {
        for (var y = 0; y < source.Height; y++)
        {
            var dy = destY + y;
            if (dy < 0 || dy >= Height)
                continue;

            for (var x = 0; x < source.Width; x++)
            {
                var dx = destX + x;
                if (dx < 0)
                    continue;

                if (dx >= Width)
                    break;
    
                var sourceCell = source[x, y];

                if (sourceCell.IsNoChange)
                    continue;

                var destCell = _cells[dx, dy];

                // Treat background/foreground transparency independently.
                var finalBackground = CellExtensions.IsTransparentColor(sourceCell.Background)
                    ? destCell.Background
                    : sourceCell.Background;

                var finalForeground = CellExtensions.IsTransparentColor(sourceCell.Foreground)
                    ? destCell.Foreground
                    : sourceCell.Foreground;

                // Fully empty cells are treated as transparent for composition (do not wipe dest rune).
                if (sourceCell.Rune.Value == ' ' &&
                    CellExtensions.IsTransparentColor(sourceCell.Background) &&
                    CellExtensions.IsTransparentColor(sourceCell.Foreground) &&
                    sourceCell.Style == TextStyle.None)
                {
                    continue;
                }

                _cells[dx, dy] = new Cell(sourceCell.Rune, finalForeground, finalBackground, sourceCell.Style);
            }
        }
    }

    private bool IsInsideBuffer(int x, int y)
        => x >= 0 && x < Width && y >= 0 && y < Height;

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"CellBuffer (Width={Width}, Height={Height}):");

        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var r = _cells[x, y].Rune;
                var v = r.Value;
                if ((v < 0x20) || (v == 0x7F) || (v >= 0x80 && v < 0xA0) || (v is 0x0085 or 0x2028 or 0x2029))
                {
                    sb.Append(' ');
                }
                else
                {
                    sb.Append(r);
                }
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }
}

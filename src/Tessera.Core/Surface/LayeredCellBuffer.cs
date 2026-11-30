using System.Text;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Surface;

/// <summary>
/// A z-ordered collection of <see cref="CellBuffer"/> layers that can be merged into a single buffer.
/// Layer 0 always exists.
/// </summary>
public sealed class LayeredCellBuffer
{
    private readonly List<Layer> _layers;

    public int Width { get; }
    public int Height { get; }

    public LayeredCellBuffer(int width, int height, RgbaColor? baseBackground = null)
    {
        Width = width;
        Height = height;

        _layers =
        [
            new Layer(0, new CellBuffer(width, height, baseBackground))
        ];
    }

    public CellBuffer BaseLayer => _layers[0].Buffer;

    public CellBuffer GetLayer(int z)
    {
        var index = FindLayerIndex(z);
        if (index >= 0)
            return _layers[index].Buffer;

        var insertAt = ~index;
        var buffer = new CellBuffer(Width, Height);
        _layers.Insert(insertAt, new Layer(z, buffer));
        return buffer;
    }

    public bool TryGetLayer(int z, out CellBuffer? buffer)
    {
        var index = FindLayerIndex(z);
        if (index >= 0)
        {
            buffer = _layers[index].Buffer;
            return true;
        }

        buffer = null;
        return false;
    }

    public void ClearAll(RgbaColor? baseBackground = null)
    {
        for (var i = 0; i < _layers.Count; i++)
        {
            var bg = i == 0 ? baseBackground : null;
            _layers[i].Buffer.Clear(bg);
        }
    }

    public CellBuffer MergeDown(RgbaColor? baseBackground = null)
        => MergeDown(baseBackground, normalizeForeground: false);

    internal CellBuffer MergeDownForScene()
        => MergeDown(baseBackground: null, normalizeForeground: true);

    private CellBuffer MergeDown(RgbaColor? baseBackground, bool normalizeForeground)
    {
        var merged = new CellBuffer(Width, Height, baseBackground);
        MergeDownInto(merged, normalizeForeground);
        return merged;
    }

    public void MergeDownInto(CellBuffer target)
        => MergeDownInto(target, normalizeForeground: false);

    private void MergeDownInto(CellBuffer target, bool normalizeForeground)
    {
        if (target.Width != Width || target.Height != Height)
            throw new ArgumentException("Target buffer dimensions must match.", nameof(target));

        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                target[x, y] = MergeCellAt(x, y, normalizeForeground);
            }
        }
    }

    private Cell MergeCellAt(int x, int y, bool normalizeForeground)
    {
        // Scan from highest z to lowest.
        // - The first non-transparent background encountered becomes the background.
        //   It occludes everything below (terminal can't alpha-blend).
        // - The first "glyph" (non-space rune) encountered becomes the glyph.
        //   If an opaque background is encountered before a glyph, lower glyphs must not show through.

        RgbaColor? background = null;
        Rune rune = new(' ');
        RgbaColor? foreground = null;
        var style = TextStyle.None;

        for (var i = _layers.Count - 1; i >= 0; i--)
        {
            var cell = _layers[i].Buffer[x, y];
            if (cell.IsNoChange)
                continue;

            var hasGlyph = cell.Rune.Value != ' ';
            if (rune.Value == ' ' && hasGlyph)
            {
                rune = cell.Rune;
                foreground = normalizeForeground && CellExtensions.IsTransparentColor(cell.Foreground)
                    ? null
                    : cell.Foreground;
                style = cell.Style;
            }

            if (background is null && !cell.IsTransparent())
            {
                background = cell.Background;

                // Opaque background occludes everything below.
                // If we haven't found a glyph above (or on this layer), we must stop here.
                break;
            }
        }

        if (rune.Value == ' ' && background is null)
            return Cell.Empty;

        return new Cell(rune, foreground, background, style);
    }

    private int FindLayerIndex(int z)
    {
        var lo = 0;
        var hi = _layers.Count - 1;

        while (lo <= hi)
        {
            var mid = lo + ((hi - lo) / 2);
            var mz = _layers[mid].Z;
            if (mz == z) return mid;
            if (mz < z) lo = mid + 1;
            else hi = mid - 1;
        }

        return ~lo;
    }

    private readonly record struct Layer(int Z, CellBuffer Buffer);
}

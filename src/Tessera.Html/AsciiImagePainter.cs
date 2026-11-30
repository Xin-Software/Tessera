using StbImageNext;
using Tessera.Core.Geometry;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Html;

internal sealed class AsciiImagePainter(ImageResult image, TextStyle style, CancellationToken token) : ICanvasPainter
{
    private static readonly string[] Density = [".", ":", "-", "=", "+", "*", "#", "%", "@"];

    public void Paint(in CanvasPaintContext context, CanvasCommandList commands)
    {
        commands.Reset();
        var bounds = context.LayoutBox.ContentBounds;
        var visible = bounds.GetIntersection(context.RenderContext.Clip);
        for (int y = visible.Y; y < visible.Bottom; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = visible.X; x < visible.Right; x++)
            {
                int col = x - bounds.X, row = y - bounds.Y;
                if (Sample(col, row, bounds.Width, bounds.Height) is { } cell)
                    commands.Write(col, row, Density[cell.Density], cell.Color, style: style);
            }
        }
    }

    private struct ColorBucket
    {
        public int Weight, Red, Green, Blue;
    }

    private (int Density, RgbaColor Color)? Sample(int col, int row, int columns, int rows)
    {
        int left = (int)((long)col * image.Width / columns);
        int top = (int)((long)row * image.Height / rows);
        int width = Math.Max(1, (int)((long)(col + 1) * image.Width / columns) - left);
        int height = Math.Max(1, (int)((long)(row + 1) * image.Height / rows) - top);
        int nx = Math.Min(8, width), ny = Math.Min(8, height);
        // Sample the centers of equally spaced subregions. Nearby RGB colors vote together.
        Span<ColorBucket> buckets = stackalloc ColorBucket[64];
        buckets.Clear();
        int winner = 0;
        long light = 0;
        for (int y = 0; y < ny; y++)
        {
            int py = top + (2 * y + 1) * height / (2 * ny);
            for (int x = 0; x < nx; x++)
            {
                int px = left + (2 * x + 1) * width / (2 * nx);
                int i = 4 * (py * image.Width + px);
                int r = image.Data[i], g = image.Data[i + 1], b = image.Data[i + 2], a = image.Data[i + 3];
                int index = ((r >> 6) << 4) | ((g >> 6) << 2) | (b >> 6);
                ref var bucket = ref buckets[index];
                bucket.Weight += a;
                bucket.Red += r * a;
                bucket.Green += g * a;
                bucket.Blue += b * a;
                if (bucket.Weight > buckets[winner].Weight) winner = index;
                light += (54 * r + 183 * g + 19 * b) * a;
            }
        }
        var dominant = buckets[winner];
        if (dominant.Weight == 0) return null;
        int density = (int)(light * (Density.Length - 1) / (256L * 255 * 255 * nx * ny));
        return (density, new RgbaColor((byte)(dominant.Red / dominant.Weight),
            (byte)(dominant.Green / dominant.Weight), (byte)(dominant.Blue / dominant.Weight)));
    }
}

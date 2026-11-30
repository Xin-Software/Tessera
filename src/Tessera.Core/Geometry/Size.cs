namespace Tessera.Core.Geometry;

/// <summary>
/// Represents a size constraint for layout measurement.
/// </summary>
public readonly struct Size
{
    public int Width { get; }
    public int Height { get; }

    public Size(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public static Size Empty => new Size(0, 0);
    public static Size Infinite => new Size(int.MaxValue, int.MaxValue);

    public bool IsEmpty => Width == 0 && Height == 0;

    public override string ToString() => $"{Width}x{Height}";
}

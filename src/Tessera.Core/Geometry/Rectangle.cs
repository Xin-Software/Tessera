namespace Tessera.Core.Geometry;

/// <summary>
/// Represents a rectangular region in screen coordinates.
/// Used to define the bounds of interactive elements.
/// </summary>
public readonly record struct Rectangle(int X, int Y, int Width, int Height)
{
    public static Rectangle New(int x, int y, int width, int height)
    {
        if (width < 0) throw new ArgumentOutOfRangeException(nameof(width), "Width cannot be negative");
        if (height < 0) throw new ArgumentOutOfRangeException(nameof(height), "Height cannot be negative");
        return new Rectangle(x, y, width, height);
    }

    public static Rectangle Empty => new Rectangle(0, 0, 0, 0);

    /// <summary>
    /// Right edge (exclusive)
    /// </summary>
    public int Right => X + Width;

    /// <summary>
    /// Bottom edge (exclusive)
    /// </summary>
    public int Bottom => Y + Height;

    public override string ToString() => $"Rectangle({X}, {Y}, {Width}, {Height})";
}

public static class RectangleGeometry
{
    extension(Rectangle rect)
    {
        public bool Contains(int x, int y)
            => x >= rect.X && x < rect.Right && y >= rect.Y && y < rect.Bottom;

        public bool Intersects(Rectangle other)
            => rect.X < other.Right && other.X < rect.Right &&
               rect.Y < other.Bottom && other.Y < rect.Bottom;

        public Rectangle GetIntersection(Rectangle other)
        {
            var left = Math.Max(rect.X, other.X);
            var top = Math.Max(rect.Y, other.Y);
            var right = Math.Min(rect.Right, other.Right);
            var bottom = Math.Min(rect.Bottom, other.Bottom);
            return new Rectangle(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
        }

        public Rectangle GetUnion(Rectangle other)
        {
            var left = Math.Min(rect.X, other.X);
            var top = Math.Min(rect.Y, other.Y);
            var right = Math.Max(rect.Right, other.Right);
            var bottom = Math.Max(rect.Bottom, other.Bottom);
            return new Rectangle(left, top, right - left, bottom - top);
        }
    }
}

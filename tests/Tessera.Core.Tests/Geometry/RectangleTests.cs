using Tessera.Core.Geometry;
using Xunit;

namespace Tessera.Core.Tests.Geometry;

public sealed class RectangleTests
{
    [Fact]
    public void New_NegativeWidth_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Rectangle.New(0, 0, -1, 1));
    }

    [Fact]
    public void New_NegativeHeight_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Rectangle.New(0, 0, 1, -1));
    }

    [Fact]
    public void New_ZeroWidthAndHeight_Accepts()
    {
        var rect = Rectangle.New(3, 4, 0, 0);

        Assert.Equal(3, rect.X);
        Assert.Equal(4, rect.Y);
        Assert.Equal(0, rect.Width);
        Assert.Equal(0, rect.Height);
    }

    [Fact]
    public void RightAndBottom_AreExclusiveEdges()
    {
        var rect = Rectangle.New(2, 3, 5, 7);

        Assert.Equal(7, rect.Right);
        Assert.Equal(10, rect.Bottom);
    }

    [Fact]
    public void Contains_TopLeftCorner_ReturnsTrue()
    {
        var rect = Rectangle.New(2, 3, 5, 7);

        Assert.True(rect.Contains(2, 3));
    }

    [Fact]
    public void Contains_ExclusiveRightAndBottom_ReturnsFalse()
    {
        var rect = Rectangle.New(2, 3, 5, 7);

        Assert.False(rect.Contains(rect.Right, 3));
        Assert.False(rect.Contains(2, rect.Bottom));
    }

    [Fact]
    public void Contains_ZeroSizeRectangle_ReturnsFalse()
    {
        var rect = Rectangle.New(2, 3, 0, 0);

        Assert.False(rect.Contains(2, 3));
    }

    [Fact]
    public void Intersects_OverlappingRectangles_ReturnsTrue()
    {
        var a = Rectangle.New(0, 0, 4, 4);
        var b = Rectangle.New(2, 2, 4, 4);

        Assert.True(a.Intersects(b));
        Assert.True(b.Intersects(a));
    }

    [Fact]
    public void Intersects_RectanglesThatTouchAtAnEdge_ReturnsFalse()
    {
        var left = Rectangle.New(0, 0, 4, 4);
        var right = Rectangle.New(4, 0, 4, 4);
        var below = Rectangle.New(0, 4, 4, 4);

        Assert.False(left.Intersects(right));
        Assert.False(left.Intersects(below));
    }

    [Fact]
    public void Intersects_WhenOneRectangleIsEmpty_ReturnsFalse()
    {
        var empty = Rectangle.Empty;
        var other = Rectangle.New(0, 0, 4, 4);

        Assert.False(empty.Intersects(other));
        Assert.False(other.Intersects(empty));
    }

    [Fact]
    public void GetIntersection_OverlappingRectangles_ReturnsOverlap()
    {
        var a = Rectangle.New(0, 0, 4, 4);
        var b = Rectangle.New(2, 1, 4, 4);

        var intersection = a.GetIntersection(b);

        Assert.Equal(new Rectangle(2, 1, 2, 3), intersection);
    }

    [Fact]
    public void GetIntersection_DisjointRectangles_HasZeroWidthAndHeight()
    {
        var a = Rectangle.New(0, 0, 2, 2);
        var b = Rectangle.New(5, 5, 2, 2);

        var intersection = a.GetIntersection(b);

        Assert.Equal(0, intersection.Width);
        Assert.Equal(0, intersection.Height);
        Assert.True(intersection.Width >= 0);
        Assert.True(intersection.Height >= 0);
    }

    [Fact]
    public void GetUnion_SeparatedRectangles_ReturnsBoundingRectangle()
    {
        var a = Rectangle.New(0, 0, 2, 2);
        var b = Rectangle.New(5, 4, 3, 1);

        var union = a.GetUnion(b);

        Assert.Equal(new Rectangle(0, 0, 8, 5), union);
    }
}

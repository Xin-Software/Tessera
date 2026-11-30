using Tessera.Core.BoxModel;
using Xunit;

namespace Tessera.Core.Tests.BoxModel;

public sealed class BoxInsetsTests
{
    [Fact]
    public void Ctor_ClampsNegativeValuesToZero()
    {
        var insets = new BoxInsets(top: -1, right: -2, bottom: 3, left: -4);

        Assert.Equal(0, insets.Top);
        Assert.Equal(0, insets.Right);
        Assert.Equal(3, insets.Bottom);
        Assert.Equal(0, insets.Left);
    }

    [Fact]
    public void Combine_AddsSideValues()
    {
        var a = new BoxInsets(1, 2, 3, 4);
        var b = new BoxInsets(10, 20, 30, 40);

        var c = BoxInsets.Combine(a, b);

        Assert.Equal(11, c.Top);
        Assert.Equal(22, c.Right);
        Assert.Equal(33, c.Bottom);
        Assert.Equal(44, c.Left);
    }

    [Fact]
    public void Totals_AreSumOfSides()
    {
        var insets = new BoxInsets(1, 2, 3, 4);

        Assert.Equal(6, insets.HorizontalTotal);
        Assert.Equal(4, insets.VerticalTotal);
    }

    [Fact]
    public void ContentOffset_IsLeftTop()
    {
        var insets = new BoxInsets(1, 2, 3, 4);
        var (x, y) = insets.ContentOffset;

        Assert.Equal(4, x);
        Assert.Equal(1, y);
    }

    [Fact]
    public void GetContentSize_NeverGoesNegative()
    {
        var insets = new BoxInsets(10, 10, 10, 10);
        var (w, h) = insets.GetContentSize(availableWidth: 5, availableHeight: 5);

        Assert.Equal(0, w);
        Assert.Equal(0, h);
    }

    [Fact]
    public void GetOuterSize_AddsInsets()
    {
        var insets = new BoxInsets(1, 2, 3, 4);
        var (w, h) = insets.GetOuterSize(contentWidth: 5, contentHeight: 6);

        Assert.Equal(5 + 6, w);
        Assert.Equal(6 + 4, h);
    }

    [Fact]
    public void Clamp_ScalesInsetsDownWhenTooLarge()
    {
        var insets = new BoxInsets(top: 10, right: 0, bottom: 0, left: 0);
        var clamped = insets.Clamp(availableWidth: 100, availableHeight: 5);

        Assert.Equal(5, clamped.Top);
        Assert.Equal(0, clamped.Right);
        Assert.Equal(0, clamped.Bottom);
        Assert.Equal(0, clamped.Left);
    }

    [Fact]
    public void Clamp_ScalesBothAxesUsingSmallestScale()
    {
        var insets = new BoxInsets(top: 10, right: 10, bottom: 0, left: 0);

        // Vertical total=10, maxVertical=5 => scale 0.5
        // Horizontal total=10, maxHorizontal=6 => scale 0.6
        // Smallest scale wins => 0.5
        var clamped = insets.Clamp(availableWidth: 6, availableHeight: 5);

        Assert.Equal(5, clamped.Top);
        Assert.Equal(5, clamped.Right);
    }
}

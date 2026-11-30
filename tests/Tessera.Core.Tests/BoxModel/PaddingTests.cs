using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.BoxModel;

public sealed class PaddingTests
{
    private static readonly TestUnitConverter UnitConverter = new();

    [Fact]
    public void Uniform_Auto_Throws()
    {
        Assert.Throws<ArgumentException>(() => Padding.Uniform(LengthValue.Auto));
    }

    [Fact]
    public void Resolve_Cells_ReturnsInsets()
    {
        var padding = Padding.FromSides(
            top: LengthValue.FromCells(1),
            right: LengthValue.FromCells(2),
            bottom: LengthValue.FromCells(3),
            left: LengthValue.FromCells(4));

        var insets = padding.Resolve(availableWidth: 100, availableHeight: 100, UnitConverter);

        Assert.Equal(1, insets.Top);
        Assert.Equal(2, insets.Right);
        Assert.Equal(3, insets.Bottom);
        Assert.Equal(4, insets.Left);
    }

    [Fact]
    public void Resolve_Percentage_UsesCorrectAxis()
    {
        var padding = Padding.FromSides(
            top: LengthValue.FromPercentage(50),
            right: LengthValue.FromPercentage(50),
            bottom: LengthValue.FromPercentage(25),
            left: LengthValue.FromPercentage(10));

        // top/bottom resolve against height; left/right against width
        var insets = padding.Resolve(availableWidth: 20, availableHeight: 10, UnitConverter);

        Assert.Equal(5, insets.Top);    // 50% of 10
        Assert.Equal(10, insets.Right); // 50% of 20
        Assert.Equal(3, insets.Bottom); // 25% of 10 rounds to 3
        Assert.Equal(2, insets.Left);   // 10% of 20
    }

    [Fact]
    public void Resolve_ClampsWhenInsetsExceedAvailableSpace()
    {
        var padding = Padding.FromSides(
            top: LengthValue.FromCells(0),
            right: LengthValue.FromPercentage(80),
            bottom: LengthValue.FromCells(0),
            left: LengthValue.FromPercentage(80));

        // would be left=8, right=8 => total 16 > width 10; expect scaled down to fit.
        var insets = padding.Resolve(availableWidth: 10, availableHeight: 10, UnitConverter);

        Assert.Equal(0, insets.Top);
        Assert.Equal(5, insets.Left);
        Assert.Equal(5, insets.Right);
        Assert.Equal(0, insets.Bottom);

        var (contentWidth, _) = insets.GetContentSize(availableWidth: 10, availableHeight: 10);
        Assert.Equal(0, contentWidth);
    }
}

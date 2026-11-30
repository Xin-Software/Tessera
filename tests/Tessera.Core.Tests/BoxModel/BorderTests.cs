using System.Text;
using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.BoxModel;

public sealed class BorderTests
{
    private static readonly TestUnitConverter UnitConverter = new();

    [Fact]
    public void Uniform_Auto_Throws()
    {
        Assert.Throws<ArgumentException>(() => Border.Uniform(LengthValue.Auto));
    }

    [Fact]
    public void Resolve_NoneStyle_ReturnsZeroInsets()
    {
        var border = Border.None;

        var insets = border.Resolve(availableWidth: 10, availableHeight: 10, UnitConverter);

        Assert.Equal(0, insets.Top);
        Assert.Equal(0, insets.Right);
        Assert.Equal(0, insets.Bottom);
        Assert.Equal(0, insets.Left);
    }

    [Fact]
    public void Resolve_UsesOneCellForNonZeroSides()
    {
        var border = Border.FromSides(
            top: LengthValue.FromCells(1),
            right: LengthValue.FromCells(0),
            bottom: LengthValue.FromCells(2),
            left: LengthValue.FromCells(0),
            style: BorderStyle.Solid);

        var insets = border.Resolve(availableWidth: 10, availableHeight: 10, UnitConverter);

        Assert.Equal(1, insets.Top);
        Assert.Equal(0, insets.Right);
        Assert.Equal(1, insets.Bottom);
        Assert.Equal(0, insets.Left);
    }

    [Fact]
    public void Resolve_PercentageRoundsAndDeterminesPresence()
    {
        // 5% of width 10 => 1 (round)
        var border = Border.Uniform(LengthValue.FromPercentage(5), BorderStyle.Solid);

        var insets = border.Resolve(availableWidth: 10, availableHeight: 10, UnitConverter);

        Assert.Equal(1, insets.Top);
        Assert.Equal(1, insets.Right);
        Assert.Equal(1, insets.Bottom);
        Assert.Equal(1, insets.Left);
    }

    [Fact]
    public void GetVisualThickness_ReturnsResolvedWidths()
    {
        var border = Border.FromSides(
            top: LengthValue.FromCells(3),
            right: LengthValue.FromCells(2),
            bottom: LengthValue.FromPercentage(50),
            left: LengthValue.FromCells(0),
            style: BorderStyle.Solid);

        var (t, r, b, l) = border.GetVisualThickness(availableWidth: 20, availableHeight: 10, UnitConverter);

        Assert.Equal(3, t);
        Assert.Equal(2, r);
        Assert.Equal(5, b); // 50% of height 10
        Assert.Equal(0, l);
    }

    [Fact]
    public void Color_IsCarriedOnBorder()
    {
        var c = new RgbaColor(1, 2, 3, 4);
        var border = Border.Uniform(LengthValue.FromCells(1), BorderStyle.Solid, color: c);

        Assert.True(border.Color.HasValue);
        Assert.Equal(c, border.Color!.Value);
    }
}

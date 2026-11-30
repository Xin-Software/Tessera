using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Values;

public sealed class LengthValueTests
{
    private sealed class TestUnitConverter : IUnitConverter
    {
        public int ConvertToCells(double value, string fromUnit, bool isVertical)
            => fromUnit.ToLowerInvariant() switch
            {
                "px" => (int)Math.Round(value / (isVertical ? 16.0 : 8.0)),
                _ => throw new ArgumentException("unsupported unit")
            };
    }

    private static readonly TestUnitConverter UnitConverter = new();

    [Fact]
    public void FromCells_ClampsNegativeToZero()
    {
        var v = LengthValue.FromCells(-5);
        Assert.Equal(LengthUnit.Cells, v.Unit);
        Assert.Equal(0, v.Resolve(availableDimension: 100, isVertical: false, UnitConverter));
    }

    [Fact]
    public void FromPercentage_ClampsToRange()
    {
        Assert.Equal(0, LengthValue.FromPercentage(-10).Value);
        Assert.Equal(100, LengthValue.FromPercentage(1000).Value);
    }

    [Theory]
    [InlineData(10, 0, 0)]
    [InlineData(10, 1, 0)]
    [InlineData(10, 5, 1)] // 0.5 -> away from zero => 1
    [InlineData(10, 25, 3)]
    [InlineData(10, 50, 5)]
    public void Resolve_Percentage_UsesAwayFromZeroRounding(int available, double pct, int expected)
    {
        var v = LengthValue.FromPercentage(pct);
        Assert.Equal(expected, v.Resolve(availableDimension: available, isVertical: false, UnitConverter));
    }

    [Fact]
    public void Resolve_Auto_ReturnsAvailableDimension()
    {
        var v = LengthValue.Auto;
        Assert.Equal(42, v.Resolve(availableDimension: 42, isVertical: true, UnitConverter));
    }

    [Fact]
    public void Resolve_Unit_UsesUnitConverterAndAxis()
    {
        var px = LengthValue.FromUnits("px", 16);

        Assert.Equal(2, px.Resolve(availableDimension: 0, isVertical: false, UnitConverter)); // 16px / 8px-per-cell
        Assert.Equal(1, px.Resolve(availableDimension: 0, isVertical: true, UnitConverter));  // 16px / 16px-per-cell
    }

    [Fact]
    public void Resolve_Unit_ThrowsWhenNoUnitString()
    {
        var v = LengthValue.FromUnits("", 1);
        Assert.ThrowsAny<Exception>(() => v.Resolve(availableDimension: 10, isVertical: false, UnitConverter));
    }
}

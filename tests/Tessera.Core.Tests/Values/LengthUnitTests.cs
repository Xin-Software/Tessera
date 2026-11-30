using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Values;

public sealed class LengthUnitTests
{
    [Fact]
    public void Auto_HasAutoType()
    {
        Assert.Equal(UnitType.Auto, LengthUnit.Auto.UnitType);
        Assert.True(LengthUnit.Auto.IsAuto);
        Assert.False(LengthUnit.Auto.HasUnit);
    }

    [Fact]
    public void Percentage_HasPercentageType()
    {
        Assert.Equal(UnitType.Percentage, LengthUnit.Percentage.UnitType);
        Assert.True(LengthUnit.Percentage.IsPercentage);
        Assert.False(LengthUnit.Percentage.HasUnit);
    }

    [Fact]
    public void Of_SetsUnitAndTryGetUnitReturnsTrue()
    {
        var u = LengthUnit.Of("px");
        Assert.Equal(UnitType.Unit, u.UnitType);
        Assert.True(u.HasUnit);
        Assert.True(u.TryGetUnit(out var s));
        Assert.Equal("px", s);
    }

    [Fact]
    public void Cells_TryGetUnitReturnsFalse()
    {
        var u = LengthUnit.Cells;
        Assert.False(u.TryGetUnit(out var s));
        Assert.Null(s);
    }
}

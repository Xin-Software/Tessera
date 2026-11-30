using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Values;

public sealed class UnitConverterTests
{
    private sealed class FakeConversion(string unit, int cells) : IUnitConversion
    {
        public string Unit { get; } = unit;
        public int ToCells(double value, bool isVertical) => cells;
    }

    [Fact]
    public void Ctor_ThrowsWhenUnitIsNullOrWhitespace()
    {
        var conversions = new IUnitConversion[]
        {
            new FakeConversion(" ", 1)
        };

        Assert.Throws<ArgumentException>(() => new UnitConverter(conversions));
    }

    [Fact]
    public void Ctor_ThrowsOnDuplicateUnit_IgnoringCase()
    {
        var conversions = new IUnitConversion[]
        {
            new FakeConversion("px", 1),
            new FakeConversion("PX", 2)
        };

        Assert.Throws<ArgumentException>(() => new UnitConverter(conversions));
    }

    [Fact]
    public void ConvertToCells_UsesMatchingConversion_IgnoringCase()
    {
        var conversions = new IUnitConversion[]
        {
            new FakeConversion("px", 7)
        };

        var converter = new UnitConverter(conversions);

        Assert.Equal(7, converter.ConvertToCells(12, fromUnit: "PX", isVertical: false));
    }

    [Fact]
    public void ConvertToCells_ThrowsWhenNoConversion()
    {
        var converter = new UnitConverter(new[] { new FakeConversion("px", 1) });

        Assert.Throws<ArgumentException>(() => converter.ConvertToCells(12, fromUnit: "em", isVertical: false));
    }
}

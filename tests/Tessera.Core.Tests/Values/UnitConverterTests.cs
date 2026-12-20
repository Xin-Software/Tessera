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

    [Fact]
    public void Ctor_ThrowsWhenConversionsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new UnitConverter(null!));
    }

    [Fact]
    public void Ctor_ThrowsWhenConversionElementIsNull()
    {
        var conversions = new IUnitConversion[]
        {
            new FakeConversion("px", 1),
            null!
        };

        Assert.Throws<ArgumentException>(() => new UnitConverter(conversions));
    }

    [Fact]
    public void ConvertToCells_IgnoresMutationsToSourceListAfterConstruction()
    {
        var conversions = new List<IUnitConversion>
        {
            new FakeConversion("px", 7)
        };

        var converter = new UnitConverter(conversions);

        conversions.Clear();
        conversions.Add(new FakeConversion("em", 3));

        Assert.Equal(7, converter.ConvertToCells(12, fromUnit: "px", isVertical: false));
        Assert.Throws<ArgumentException>(() => converter.ConvertToCells(12, fromUnit: "em", isVertical: false));
    }

    [Fact]
    public void ConvertToCells_ThrowsWhenFromUnitIsNull()
    {
        var converter = new UnitConverter(new[] { new FakeConversion("px", 1) });

        Assert.Throws<ArgumentNullException>(() => converter.ConvertToCells(12, fromUnit: null!, isVertical: false));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void ConvertToCells_ThrowsWhenFromUnitIsWhitespace(string fromUnit)
    {
        var converter = new UnitConverter(new[] { new FakeConversion("px", 1) });

        Assert.Throws<ArgumentException>(() => converter.ConvertToCells(12, fromUnit, isVertical: false));
    }
}

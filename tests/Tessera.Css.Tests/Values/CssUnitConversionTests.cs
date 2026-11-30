using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Css.Tests.Values;

public sealed class CssUnitConversionTests
{
    [Theory]
    [InlineData("px", 20, 2, 1)]
    [InlineData("px", 24, 3, 2)]
    [InlineData("em", 1.25, 2, 1)]
    [InlineData("em", 1.5, 3, 2)]
    [InlineData("rem", 1.25, 2, 1)]
    [InlineData("rem", 1.5, 3, 2)]
    [InlineData("px", -24, 0, 0)]
    [InlineData("em", -1.5, 0, 0)]
    [InlineData("rem", -1.5, 0, 0)]
    public void RegisteredConversion_RoundsAndClampsHorizontalAndVerticalCellCounts(
        string unit, double value, int horizontalCells, int verticalCells)
    {
        using var services = new ServiceCollection().AddCss().BuildServiceProvider();
        var conversion = Assert.Single(services.GetServices<IUnitConversion>(), candidate => candidate.Unit == unit);

        Assert.Equal(horizontalCells, conversion.ToCells(value, isVertical: false));
        Assert.Equal(verticalCells, conversion.ToCells(value, isVertical: true));
    }
}

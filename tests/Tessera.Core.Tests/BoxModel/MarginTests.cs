using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.BoxModel;

public sealed class MarginTests
{
    private static readonly TestUnitConverter UnitConverter = new();

    [Fact]
    public void Resolve_UsesCorrectAxis()
    {
        var margin = Margin.FromSides(
            top: LengthValue.FromPercentage(50),
            right: LengthValue.FromPercentage(50),
            bottom: LengthValue.FromPercentage(25),
            left: LengthValue.FromPercentage(10));

        var insets = margin.Resolve(availableWidth: 20, availableHeight: 10, UnitConverter);

        Assert.Equal(5, insets.Top);
        Assert.Equal(10, insets.Right);
        Assert.Equal(3, insets.Bottom);
        Assert.Equal(2, insets.Left);
    }

    [Fact]
    public void Resolve_AllowsAutoAndResolvesToAvailableDimension()
    {
        var margin = Margin.FromSides(
            top: LengthValue.Auto,
            right: LengthValue.Auto,
            bottom: LengthValue.Auto,
            left: LengthValue.Auto);

        var insets = margin.Resolve(availableWidth: 12, availableHeight: 7, UnitConverter);

        Assert.Equal(7, insets.Top);
        Assert.Equal(12, insets.Right);
        Assert.Equal(7, insets.Bottom);
        Assert.Equal(12, insets.Left);
    }
}

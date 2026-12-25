using Tessera.Core.Values;
using Tessera.Css;
using Xunit;

namespace Tessera.Css.Tests.Parsing;

public sealed class CssWidthParserTests
{
    private static readonly string OverflowingNumber = "1" + new string('0', 309);

    [Theory]
    [InlineData("px")]
    [InlineData("em")]
    [InlineData("rem")]
    [InlineData("%")]
    [InlineData("")]
    public void TryParse_RejectsNonFiniteOverflowingLengths(string unit)
    {
        Assert.False(CssWidthParser.TryParse(OverflowingNumber + unit, out var width));
        Assert.Equal(LengthValue.Auto, width);
    }

    [Theory]
    [InlineData("2147483648")]
    [InlineData("3000000000")]
    public void TryParse_RejectsUnitlessCellCountsAboveIntMaxValue(string input)
    {
        Assert.False(CssWidthParser.TryParse(input, out var width));
        Assert.Equal(LengthValue.Auto, width);
    }

    [Theory]
    [InlineData("2147483647")]
    [InlineData("2147483647.9")]
    public void TryParse_AcceptsBoundaryUnitlessCellCounts(string input)
    {
        Assert.True(CssWidthParser.TryParse(input, out var width));
        Assert.Equal(LengthValue.FromCells(int.MaxValue), width);
    }
}

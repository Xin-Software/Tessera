using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Tessera.Css;
using Tessera.Css.Parsing;
using Xunit;

namespace Tessera.Css.Tests.Parsing;

public sealed class CssBoxParserTests
{
    [Fact]
    public void WidthParserReturnsExactSupportedValuesAndRejectsInvalidInput()
    {
        Assert.True(CssWidthParser.TryParse("12.5px", out var width));
        Assert.Equal(LengthValue.FromUnits("px", 12.5), width);

        Assert.True(CssWidthParser.TryParse("auto", out width));
        Assert.Equal(LengthValue.Auto, width);

        Assert.True(CssWidthParser.TryParse("35%", out width));
        Assert.Equal(LengthValue.FromPercentage(35), width);

        Assert.False(CssWidthParser.TryParse("wide", out _));
    }

    [Fact]
    public void WidthParserPreservesComputedUnitsAndCellTruncation()
    {
        Assert.True(CssWidthParser.TryParse(" 144PX ", out var width));
        Assert.Equal(LengthValue.FromUnits("px", 144), width);

        Assert.True(CssWidthParser.TryParse(".5em", out width));
        Assert.Equal(LengthValue.FromUnits("em", 0.5), width);

        Assert.True(CssWidthParser.TryParse("1.25rem", out width));
        Assert.Equal(LengthValue.FromUnits("rem", 1.25), width);

        Assert.True(CssWidthParser.TryParse("3.9", out width));
        Assert.Equal(LengthValue.FromCells(3), width);

        Assert.True(CssWidthParser.TryParse("125%", out width));
        Assert.Equal(LengthValue.FromPercentage(100), width);
    }

    [Theory]
    [InlineData("+1px")]
    [InlineData("-1px")]
    [InlineData("1e2px")]
    [InlineData("1..2px")]
    [InlineData("1 px")]
    [InlineData("1vh")]
    [InlineData("1px !important")]
    public void WidthParserRejectsUnsupportedLengthSyntax(string input)
    {
        Assert.False(CssWidthParser.TryParse(input, out var width));
        Assert.Equal(LengthValue.Auto, width);
    }

    [Fact]
    public void MarginParserExpandsFourValuesInTopRightBottomLeftOrder()
    {
        Assert.True(CssMarginParser.TryParse("1 2 3 4", out var margin));

        Assert.Equal(LengthValue.FromCells(1), margin.Top);
        Assert.Equal(LengthValue.FromCells(2), margin.Right);
        Assert.Equal(LengthValue.FromCells(3), margin.Bottom);
        Assert.Equal(LengthValue.FromCells(4), margin.Left);
        Assert.Equal(LengthValue.FromPercentage(25), CssMarginParser.TryParseIndividual("25%"));
        Assert.Null(CssMarginParser.TryParseIndividual("invalid"));
        Assert.False(CssMarginParser.TryParse("invalid", out _));
    }

    [Fact]
    public void PaddingParserExpandsThreeValuesInTopHorizontalBottomOrder()
    {
        Assert.True(CssPaddingParser.TryParse("1 2 3", out var padding));

        Assert.Equal(LengthValue.FromCells(1), padding.Top);
        Assert.Equal(LengthValue.FromCells(2), padding.Right);
        Assert.Equal(LengthValue.FromCells(3), padding.Bottom);
        Assert.Equal(LengthValue.FromCells(2), padding.Left);
        Assert.Equal(LengthValue.FromUnits("px", 8), CssPaddingParser.TryParseIndividual("8px"));
        Assert.Null(CssPaddingParser.TryParseIndividual("invalid"));
        Assert.False(CssPaddingParser.TryParse("invalid", out _));
    }

    [Fact]
    public void BorderParserExpandsFourWidthsAndParsesIndividualValues()
    {
        Assert.True(CssBorderParser.TryParse("1 2 3 4 dotted", out var border));

        Assert.Equal(LengthValue.FromCells(1), border.Top);
        Assert.Equal(LengthValue.FromCells(2), border.Right);
        Assert.Equal(LengthValue.FromCells(3), border.Bottom);
        Assert.Equal(LengthValue.FromCells(4), border.Left);
        Assert.Equal(BorderStyle.Dotted, border.Style);
        Assert.Equal(LengthValue.FromCells(3), CssBorderParser.TryParseWidth("thick"));
        Assert.Equal(BorderStyle.Dashed, CssBorderParser.TryParseStyle("dashed"));
        Assert.Null(CssBorderParser.TryParseWidth("wide"));
        Assert.Null(CssBorderParser.TryParseStyle("wavy"));
        Assert.False(CssBorderParser.TryParse("invalid", out _));
    }

    [Fact]
    public void GapParserReturnsRowThenColumnAndParsesIndividualValue()
    {
        Assert.True(CssGapParser.TryParse("2 3", out var gap));

        Assert.Equal(LengthValue.FromCells(2), gap.RowGap);
        Assert.Equal(LengthValue.FromCells(3), gap.ColumnGap);
        Assert.Equal(LengthValue.FromCells(4), CssGapParser.TryParseIndividual("4"));
        Assert.Null(CssGapParser.TryParseIndividual("wide"));
        Assert.False(CssGapParser.TryParse("wide", out _));
    }
}

using Tessera.Core.BoxModel;
using Tessera.Core.Values;
using Tessera.Css;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes;
using Tessera.Css.Models.Nodes.Border;
using Tessera.Css.Models.Nodes.Grid;
using Tessera.Css.Models.Nodes.Margin;
using Tessera.Css.Models.Nodes.Padding;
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

    [Theory]
    [InlineData("1px solid red garbage")]
    [InlineData("solid dashed")]
    [InlineData("1 2 3 4 5")]
    public void BorderParserRejectsTrailingTokensAndResetsResult(string input)
    {
        Assert.False(CssBorderParser.TryParse(input, out var border));
        Assert.Equal(Border.None, border);
    }

    [Theory]
    [InlineData("2px bogus")]
    [InlineData("thick extra")]
    public void BorderWidthParserRejectsTrailingTokens(string input)
    {
        Assert.Null(CssBorderParser.TryParseWidth(input));
    }

    [Theory]
    [InlineData("solid dashed")]
    [InlineData("dashed extra")]
    public void BorderStyleParserRejectsTrailingTokens(string input)
    {
        Assert.Null(CssBorderParser.TryParseStyle(input));
    }

    [Theory]
    [InlineData("1 2 3 4 5")]
    [InlineData("10px bogus")]
    public void MarginParserRejectsTrailingTokensAndResetsResult(string input)
    {
        Assert.False(CssMarginParser.TryParse(input, out var margin));
        Assert.Equal(Margin.None, margin);
    }

    [Theory]
    [InlineData("10px 20px")]
    [InlineData("10px bogus")]
    public void MarginIndividualParserRejectsTrailingTokens(string input)
    {
        Assert.Null(CssMarginParser.TryParseIndividual(input));
    }

    [Theory]
    [InlineData("1 2 3 4 5")]
    [InlineData("10px bogus")]
    public void PaddingParserRejectsTrailingTokensAndResetsResult(string input)
    {
        Assert.False(CssPaddingParser.TryParse(input, out var padding));
        Assert.Equal(Padding.None, padding);
    }

    [Theory]
    [InlineData("10px 20px")]
    [InlineData("8px bogus")]
    public void PaddingIndividualParserRejectsTrailingTokens(string input)
    {
        Assert.Null(CssPaddingParser.TryParseIndividual(input));
    }

    [Fact]
    public void BoxParsersAcceptLeadingAndTrailingWhitespace()
    {
        Assert.True(CssBorderParser.TryParse(" 1px solid red ", out var border));
        Assert.Equal(LengthValue.FromUnits("px", 1), border.Top);
        Assert.Equal(BorderStyle.Solid, border.Style);

        Assert.Equal(LengthValue.FromCells(3), CssBorderParser.TryParseWidth(" thick "));
        Assert.Equal(BorderStyle.Solid, CssBorderParser.TryParseStyle(" solid "));

        Assert.True(CssMarginParser.TryParse(" 1 2 ", out var margin));
        Assert.Equal(LengthValue.FromCells(1), margin.Top);
        Assert.Equal(LengthValue.FromCells(2), margin.Right);
        Assert.Equal(LengthValue.FromCells(1), margin.Bottom);
        Assert.Equal(LengthValue.FromCells(2), margin.Left);
        Assert.Equal(LengthValue.FromUnits("px", 8), CssMarginParser.TryParseIndividual(" 8px "));

        Assert.True(CssPaddingParser.TryParse(" 1 2 ", out var padding));
        Assert.Equal(LengthValue.FromCells(1), padding.Top);
        Assert.Equal(LengthValue.FromCells(2), padding.Right);
        Assert.Equal(LengthValue.FromCells(1), padding.Bottom);
        Assert.Equal(LengthValue.FromCells(2), padding.Left);
        Assert.Equal(LengthValue.FromUnits("px", 8), CssPaddingParser.TryParseIndividual(" 8px "));
    }

    [Fact]
    public void BoxLengthsPreserveUnitsAndOnlyLimitUnitlessCells()
    {
        AssertBoxLength("3.9", LengthValue.FromCells(3));
        AssertBoxLength("125%", LengthValue.FromPercentage(100));
        AssertBoxLength("2.5VH", LengthValue.FromUnits("vh", 2.5));
        AssertBoxLength("2147483648PX", LengthValue.FromUnits("px", 2147483648d));
        AssertBoxLength(new string('9', 310) + "px", null);
        AssertBoxLength("2 px", null);
    }

    private static void AssertBoxLength(string input, LengthValue? expected)
    {
        Assert.Equal(expected, CssMarginParser.TryParseIndividual(input));
        Assert.Equal(expected, CssPaddingParser.TryParseIndividual(input));
        Assert.Equal(expected, CssGapParser.TryParseIndividual(input));
        Assert.Equal(expected, CssBorderParser.TryParseWidth(input));
    }

    [Fact]
    public void BoxKeywordsRemainSpecificToTheirProperties()
    {
        Assert.Equal(LengthValue.Auto, CssMarginParser.TryParseIndividual("AuTo"));
        Assert.Null(CssPaddingParser.TryParseIndividual("auto"));
        Assert.Null(CssGapParser.TryParseIndividual("auto"));
        Assert.Null(CssBorderParser.TryParseWidth("auto"));

        Assert.Equal(LengthValue.FromCells(2), CssBorderParser.TryParseWidth("MeDiUm"));
        Assert.Null(CssMarginParser.TryParseIndividual("medium"));
        Assert.Null(CssPaddingParser.TryParseIndividual("medium"));
        Assert.Null(CssGapParser.TryParseIndividual("medium"));
    }

    [Fact]
    public void BoxLengthsRestoreTheTokenPositionOnOverflow()
    {
        ICssParsingNode<LengthValue>[] nodes =
            [new MarginValueNode(), new PaddingValueNode(), new GapValueNode(), new BorderWidthValueNode()];
        foreach (var node in nodes)
        {
            var stream = new CssTokenStream(CssValueLexer.Tokenize("1 2147483648"));
            stream.Consume();
            if (node is BorderWidthValueNode)
                stream.Consume();

            var mark = stream.Mark();
            Assert.False(node.TryMatch(stream, out var value));
            Assert.Equal(LengthValue.None, value);
            Assert.Equal(mark, stream.Mark());
        }
    }

    [Fact]
    public void SpacingValuesConsumeLeadingWhitespaceAndLeaveTheNextValue()
    {
        ICssParsingNode<LengthValue>[] nodes =
            [new MarginValueNode(), new PaddingValueNode(), new GapValueNode()];
        foreach (var node in nodes)
        {
            var stream = new CssTokenStream(CssValueLexer.Tokenize(" 2px 3"));
            Assert.True(node.TryMatch(stream, out var length));
            Assert.Equal(LengthValue.FromUnits("px", 2), length);
            Assert.Equal(CssTokenType.Whitespace, stream.Peek().Type);
            Assert.Equal("3", stream.Peek(1).Value);
        }
    }

    [Fact]
    public void BorderWidthLeavesWhitespaceAndStyleForTheBorderParser()
    {
        var stream = new CssTokenStream(CssValueLexer.Tokenize(" 2px solid"));
        var node = new BorderWidthValueNode();
        Assert.False(node.TryMatch(stream, out _));
        Assert.Equal(0, stream.Mark());

        stream.SkipWhitespace();
        Assert.True(node.TryMatch(stream, out var width));
        Assert.Equal(LengthValue.FromUnits("px", 2), width);
        Assert.Equal(CssTokenType.Whitespace, stream.Peek().Type);
        Assert.Equal("solid", stream.Peek(1).Value);
    }

    [Theory]
    [InlineData("2147483648")]
    [InlineData("3000000000")]
    public void BoxParsersRejectUnitlessCellCountsAboveIntMaxValue(string input)
    {
        Assert.False(CssMarginParser.TryParse(input, out var margin));
        Assert.Equal(Margin.None, margin);
        Assert.Null(CssMarginParser.TryParseIndividual(input));

        Assert.False(CssPaddingParser.TryParse(input, out var padding));
        Assert.Equal(Padding.None, padding);
        Assert.Null(CssPaddingParser.TryParseIndividual(input));

        Assert.False(CssGapParser.TryParse(input, out var gap));
        Assert.Equal(GridGap.None, gap);
        Assert.Null(CssGapParser.TryParseIndividual(input));

        Assert.False(CssBorderParser.TryParse(input, out var border));
        Assert.Equal(Border.None, border);
        Assert.Null(CssBorderParser.TryParseWidth(input));
    }

    [Theory]
    [InlineData("2147483647")]
    [InlineData("2147483647.9")]
    public void BoxParsersAcceptBoundaryUnitlessCellCounts(string input)
    {
        var expected = LengthValue.FromCells(int.MaxValue);

        Assert.True(CssMarginParser.TryParse(input, out var margin));
        Assert.Equal(expected, margin.Top);
        Assert.Equal(expected, margin.Right);
        Assert.Equal(expected, margin.Bottom);
        Assert.Equal(expected, margin.Left);
        Assert.Equal(expected, CssMarginParser.TryParseIndividual(input));

        Assert.True(CssPaddingParser.TryParse(input, out var padding));
        Assert.Equal(expected, padding.Top);
        Assert.Equal(expected, padding.Right);
        Assert.Equal(expected, padding.Bottom);
        Assert.Equal(expected, padding.Left);
        Assert.Equal(expected, CssPaddingParser.TryParseIndividual(input));

        Assert.True(CssGapParser.TryParse(input, out var gap));
        Assert.Equal(expected, gap.RowGap);
        Assert.Equal(expected, gap.ColumnGap);
        Assert.Equal(expected, CssGapParser.TryParseIndividual(input));

        Assert.True(CssBorderParser.TryParse(input, out var border));
        Assert.Equal(expected, border.Top);
        Assert.Equal(expected, border.Right);
        Assert.Equal(expected, border.Bottom);
        Assert.Equal(expected, border.Left);
        Assert.Equal(expected, CssBorderParser.TryParseWidth(input));
    }
}

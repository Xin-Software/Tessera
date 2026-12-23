using Tessera.Core.Values;
using Tessera.Css;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Common;
using Xunit;

namespace Tessera.Css.Tests.Parsing;

public sealed class CssGridTemplateParserTests
{
    [Fact]
    public void ColumnParser_ReturnsExactTracksAndRepeatPattern()
    {
        Assert.True(CssGridTemplateColumnParser.TryParse("2 3fr auto repeat(2, 4px 50%)", out var tracks));

        Assert.Collection(tracks,
            track => Assert.Equal(new GridTemplateColumns.FixedTrack(2), track),
            track => Assert.Equal(new GridTemplateColumns.FractionTrack(3), track),
            track => Assert.Equal(new GridTemplateColumns.AutoTrack(), track),
            track =>
            {
                var repeat = Assert.IsType<GridTemplateColumns.RepeatTrack>(track);
                Assert.Equal(2, repeat.Count);
                Assert.Collection(repeat.Pattern,
                    repeated => Assert.Equal(new GridTemplateColumns.LengthTrack(LengthValue.FromUnits("px", 4)), repeated),
                    repeated => Assert.Equal(new GridTemplateColumns.LengthTrack(LengthValue.FromPercentage(50)), repeated));
            });
    }

    [Fact]
    public void RowParser_ReturnsExactTracksAndRepeatPattern()
    {
        Assert.True(CssGridTemplateRowParser.TryParse("2 3fr auto repeat(2, 4px 50%)", out var tracks));

        Assert.Collection(tracks,
            track => Assert.Equal(new GridTemplateRows.FixedTrack(2), track),
            track => Assert.Equal(new GridTemplateRows.FractionTrack(3), track),
            track => Assert.Equal(new GridTemplateRows.AutoTrack(), track),
            track =>
            {
                var repeat = Assert.IsType<GridTemplateRows.RepeatTrack>(track);
                Assert.Equal(2, repeat.Count);
                Assert.Collection(repeat.Pattern,
                    repeated => Assert.Equal(new GridTemplateRows.LengthTrack(LengthValue.FromUnits("px", 4)), repeated),
                    repeated => Assert.Equal(new GridTemplateRows.LengthTrack(LengthValue.FromPercentage(50)), repeated));
            });
    }

    [Theory]
    [InlineData("")]
    [InlineData("repeat(0, 1fr)")]
    [InlineData("auto invalid")]
    public void ColumnParser_RejectsInvalidTemplate(string input)
    {
        Assert.False(CssGridTemplateColumnParser.TryParse(input, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("repeat(0, 1fr)")]
    [InlineData("auto invalid")]
    public void RowParser_RejectsInvalidTemplate(string input)
    {
        Assert.False(CssGridTemplateRowParser.TryParse(input, out _));
    }

    [Fact]
    public void NumberNode_RejectsNonFiniteOverflowAndResetsStream()
    {
        var overflowingNumber = new string('9', 310);
        var stream = new CssTokenStream(CssValueLexer.Tokenize(overflowingNumber));
        var originalMark = stream.Mark();
        var node = new NumberNode();

        Assert.False(node.TryMatch(stream, out var result));
        Assert.Equal(default, result);
        Assert.Equal(originalMark, stream.Mark());
        Assert.Equal(CssTokenType.Number, stream.Peek().Type);
        Assert.Equal(overflowingNumber, stream.Peek().Value);
    }

    [Fact]
    public void ColumnParser_RejectsNonFiniteNumber()
    {
        Assert.False(CssGridTemplateColumnParser.TryParse(new string('9', 310) + "fr", out _));
    }

    [Fact]
    public void RowParser_RejectsNonFiniteNumber()
    {
        Assert.False(CssGridTemplateRowParser.TryParse(new string('9', 310) + "fr", out _));
    }

    [Theory]
    [InlineData("2147483648")]
    [InlineData("3000000000")]
    public void ColumnParser_RejectsOutOfRangeFixedTrack(string input)
    {
        Assert.False(CssGridTemplateColumnParser.TryParse(input, out _));
    }

    [Theory]
    [InlineData("2147483648")]
    [InlineData("3000000000")]
    public void RowParser_RejectsOutOfRangeFixedTrack(string input)
    {
        Assert.False(CssGridTemplateRowParser.TryParse(input, out _));
    }

    [Fact]
    public void ColumnParser_AcceptsMaxIntFixedTrack()
    {
        Assert.True(CssGridTemplateColumnParser.TryParse("2147483647", out var tracks));
        Assert.Equal(new GridTemplateColumns.FixedTrack(int.MaxValue), Assert.Single(tracks));
    }

    [Fact]
    public void RowParser_AcceptsMaxIntFixedTrack()
    {
        Assert.True(CssGridTemplateRowParser.TryParse("2147483647", out var tracks));
        Assert.Equal(new GridTemplateRows.FixedTrack(int.MaxValue), Assert.Single(tracks));
    }
}

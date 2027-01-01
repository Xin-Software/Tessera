using Tessera.Core.Values;
using Tessera.Css;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Common;
using Tessera.Css.Models.Nodes.Grid;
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

    [Fact]
    public void BothAxesRoundFixedTracksAndPreserveUnitSpelling()
    {
        const string input = "0 2.5 3.5 2EM .5FR";
        Assert.True(CssGridTemplateColumnParser.TryParse(input, out var columns));
        Assert.True(CssGridTemplateRowParser.TryParse(input, out var rows));

        Assert.Collection(columns,
            item => Assert.Equal(new GridTemplateColumns.FixedTrack(1), item),
            item => Assert.Equal(new GridTemplateColumns.FixedTrack(2), item),
            item => Assert.Equal(new GridTemplateColumns.FixedTrack(4), item),
            item => Assert.Equal(new GridTemplateColumns.LengthTrack(LengthValue.FromUnits("EM", 2)), item),
            item => Assert.Equal(new GridTemplateColumns.FractionTrack(0.5), item));
        Assert.Collection(rows,
            item => Assert.Equal(new GridTemplateRows.FixedTrack(1), item),
            item => Assert.Equal(new GridTemplateRows.FixedTrack(2), item),
            item => Assert.Equal(new GridTemplateRows.FixedTrack(4), item),
            item => Assert.Equal(new GridTemplateRows.LengthTrack(LengthValue.FromUnits("EM", 2)), item),
            item => Assert.Equal(new GridTemplateRows.FractionTrack(0.5), item));
    }

    [Fact]
    public void RepeatAndTemplateKeepTheirOwnSeparatorRules()
    {
        const string input = " REPEAT ( 2 , auto, 1fr, ) ,, 3 , ";
        Assert.True(CssGridTemplateColumnParser.TryParse(input, out var columns));
        Assert.True(CssGridTemplateRowParser.TryParse(input, out var rows));

        var column = Assert.IsType<GridTemplateColumns.RepeatTrack>(columns[0]);
        var row = Assert.IsType<GridTemplateRows.RepeatTrack>(rows[0]);
        Assert.Equal(2, column.Count);
        Assert.Equal(2, row.Count);
        Assert.Collection(column.Pattern,
            item => Assert.IsType<GridTemplateColumns.AutoTrack>(item),
            item => Assert.Equal(new GridTemplateColumns.FractionTrack(1), item));
        Assert.Collection(row.Pattern,
            item => Assert.IsType<GridTemplateRows.AutoTrack>(item),
            item => Assert.Equal(new GridTemplateRows.FractionTrack(1), item));
        Assert.Equal(new GridTemplateColumns.FixedTrack(3), columns[1]);
        Assert.Equal(new GridTemplateRows.FixedTrack(3), rows[1]);
    }

    [Fact]
    public void OverflowRestoresSingleTracksButLeavesTemplatesAtTheInvalidToken()
    {
        const string input = "auto 2147483647.5";
        var stream = new CssTokenStream(CssValueLexer.Tokenize(input));
        stream.Consume();
        var beforeSpace = stream.Mark();

        Assert.False(new TrackNode().TryMatch(stream, out _));
        Assert.Equal(beforeSpace, stream.Mark());
        Assert.False(new RowTrackNode().TryMatch(stream, out _));
        Assert.Equal(beforeSpace, stream.Mark());

        var columns = new CssTokenStream(CssValueLexer.Tokenize(input));
        var rows = new CssTokenStream(CssValueLexer.Tokenize(input));
        Assert.False(new GridTemplateColumnsNode().TryMatch(columns, out _));
        Assert.False(new GridTemplateRowsNode().TryMatch(rows, out _));
        Assert.Equal("2147483647.5", columns.Peek().Value);
        Assert.Equal("2147483647.5", rows.Peek().Value);
    }

    [Theory]
    [InlineData("repeat(1.5, auto)")]
    [InlineData("repeat(2147483648, 1fr)")]
    [InlineData("repeat(2, 2147483647.5)")]
    [InlineData("repeat(2, auto,, 1fr)")]
    [InlineData("repeat(2, repeat(3, auto))")]
    [InlineData("repeat(2, 1fr")]
    public void InvalidRepeatRestoresItsStartAndRejectsTheWholeTemplate(string input)
    {
        var stream = new CssTokenStream(CssValueLexer.Tokenize("1  " + input));
        stream.Consume();
        var mark = stream.Mark();

        Assert.False(new RepeatTrackNode().TryMatch(stream, out var column));
        Assert.Null(column);
        Assert.Equal(mark, stream.Mark());
        Assert.False(new RowRepeatTrackNode().TryMatch(stream, out var row));
        Assert.Null(row);
        Assert.Equal(mark, stream.Mark());

        Assert.False(CssGridTemplateColumnParser.TryParse("1 " + input, out var columns));
        Assert.Empty(columns);
        Assert.False(CssGridTemplateRowParser.TryParse("1 " + input, out var rows));
        Assert.Empty(rows);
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

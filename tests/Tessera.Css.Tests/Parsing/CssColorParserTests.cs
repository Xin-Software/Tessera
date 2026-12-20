using Tessera.Core.Values;
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Color;
using Tessera.Css.Parsing;
using Xunit;

namespace Tessera.Css.Tests.Parsing;

public sealed class CssColorParserTests
{
    [Theory]
    [InlineData("red", 255, 0, 0, 255)]
    [InlineData(" TrAnSpArEnT !IMPORTANT ", 0, 0, 0, 0)]
    [InlineData("#123456", 18, 52, 86, 255)]
    [InlineData("#1aB", 17, 170, 187, 255)]
    [InlineData("#1aB4", 17, 170, 187, 68)]
    [InlineData("#12345678 !important", 18, 52, 86, 120)]
    [InlineData("rgb(12, 34, 56)", 12, 34, 56, 255)]
    [InlineData("rgba(12, 34, 56, 0.5)", 12, 34, 56, 128)]
    [InlineData("rgba(10, 34, 300, 2)", 10, 34, 255, 255)]
    [InlineData("rgba(12, 34, 56, 0)", 12, 34, 56, 0)]
    public void TryParse_ReturnsExactColor(string input, byte red, byte green, byte blue, byte alpha)
    {
        Assert.True(CssColorParser.TryParse(input, out var color));
        Assert.Equal(new RgbaColor(red, green, blue, alpha), color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-color")]
    [InlineData("#12345")]
    [InlineData("# 12345")]
    [InlineData("#12 34 5")]
    [InlineData("#123456789")]
    [InlineData("red blue")]
    [InlineData("rgb(1, 2)")]
    public void TryParse_RejectsInvalidColor(string? input)
    {
        Assert.False(CssColorParser.TryParse(input, out _));
    }

    [Theory]
    [InlineData("#12345678solid")]
    [InlineData("#123456789")]
    public void TryMatch_RejectsOverlongContiguousTokensAndResetsStream(string input)
    {
        var stream = new CssTokenStream(CssValueLexer.Tokenize(input));
        var node = new HexColorNode();

        Assert.False(node.TryMatch(stream, out var result));
        Assert.Equal(default, result);
        Assert.Equal(CssTokenType.Delim, stream.Peek().Type);
        Assert.Equal("#", stream.Peek().Value);
    }

    [Fact]
    public void TryMatch_ParsesEightDigitHexAndLeavesFollowingTokens()
    {
        var stream = new CssTokenStream(CssValueLexer.Tokenize("#12345678 solid"));
        var node = new HexColorNode();

        Assert.True(node.TryMatch(stream, out var color));
        Assert.Equal(new RgbaColor(0x12, 0x34, 0x56, 0x78), color);
        Assert.Equal(CssTokenType.Whitespace, stream.Peek().Type);
        stream.Consume();
        Assert.Equal(CssTokenType.Ident, stream.Peek().Type);
        Assert.Equal("solid", stream.Peek().Value);
    }

    [Fact]
    public void TryParse_RejectsHexLiteralWithTrailingContiguousLetters()
    {
        Assert.False(CssColorParser.TryParse("#12345678abc", out _));
    }

    [Fact]
    public void TryParse_ResolvesVariableValue()
    {
        Assert.True(CssColorParser.TryParse("var(--accent)", name => name == "--accent" ? "#123456" : null, out var color));
        Assert.Equal(new RgbaColor(18, 52, 86), color);
    }

    [Fact]
    public void TryParse_ResolvesEachVariableUseAgainstItsCurrentResolver()
    {
        const string input = "var(--accent, #fff)";
        string resolved = "#abc";
        string? Resolve(string key) => key == "--accent" ? resolved : null;

        Assert.True(CssColorParser.TryParse(input, Resolve, out var color));
        Assert.Equal(new RgbaColor(170, 187, 204), color);

        resolved = "rgb(12, 34, 56)";
        Assert.True(CssColorParser.TryParse(input, Resolve, out color));
        Assert.Equal(new RgbaColor(12, 34, 56), color);
    }

    [Fact]
    public void TryParse_UsesFallbackWhenVariableIsMissing()
    {
        Assert.True(CssColorParser.TryParse("var(--accent, blue)", _ => null, out var color));
        Assert.Equal(new RgbaColor(0, 0, 255), color);
    }
}

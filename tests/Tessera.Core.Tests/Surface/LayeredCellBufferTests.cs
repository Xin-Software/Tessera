using System.Text;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Surface;

public sealed class LayeredCellBufferTests
{
    [Fact]
    public void MergeDown_TopTransparentSpaceDoesNotOverwriteLowerGlyph()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: null);

        var top = layers.GetLayer(1);
        top[0, 0] = new Cell(new Rune(' '), foreground: null, background: null);

        var merged = layers.MergeDown();

        Assert.Equal('A', (char)merged[0, 0].Rune.Value);
        Assert.False(merged[0, 0].Background.HasValue);
    }

    [Fact]
    public void MergeDown_TopOpaqueBackgroundOccludesLowerGlyphs()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        // Bottom layer has glyph.
        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: null);

        // Top layer has opaque background but no glyph.
        var top = layers.GetLayer(1);
        top[0, 0] = new Cell(new Rune(' '), foreground: null, background: new RgbaColor(255, 0, 0, 255));

        var merged = layers.MergeDown();

        Assert.Equal(' ', (char)merged[0, 0].Rune.Value);
        Assert.True(merged[0, 0].Background.HasValue);
        Assert.Equal((byte)255, merged[0, 0].Background!.Value.A);
    }

    [Fact]
    public void MergeDown_TopOpaqueBackgroundAndGlyphWins()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: new RgbaColor(0, 0, 255, 255));

        var top = layers.GetLayer(1);
        top[0, 0] = new Cell(new Rune('B'), foreground: new RgbaColor(255, 255, 255, 255), background: new RgbaColor(255, 0, 0, 255), style: TextStyle.Bold);

        var merged = layers.MergeDown();

        Assert.Equal('B', (char)merged[0, 0].Rune.Value);
        Assert.True(merged[0, 0].Background.HasValue);
        Assert.Equal((byte)255, merged[0, 0].Background!.Value.A);
        Assert.True(merged[0, 0].Foreground.HasValue);
        Assert.Equal(TextStyle.Bold, merged[0, 0].Style);
    }

    [Fact]
    public void MergeDown_GlyphAboveOpaqueBackgroundBelow_UsesTopGlyphAndLowerBackground()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune(' '), foreground: null, background: new RgbaColor(0, 255, 0, 255));

        var top = layers.GetLayer(10);
        top[0, 0] = new Cell(new Rune('X'), foreground: new RgbaColor(255, 255, 0, 255), background: null);

        var merged = layers.MergeDown();

        Assert.Equal('X', (char)merged[0, 0].Rune.Value);
        Assert.True(merged[0, 0].Background.HasValue);
        Assert.Equal((byte)255, merged[0, 0].Background!.Value.A);
        Assert.True(merged[0, 0].Foreground.HasValue);
    }

    [Fact]
    public void MergeDown_TopNoChangeIsIgnored()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: null);

        var top = layers.GetLayer(1);
        top[0, 0] = Cell.NoChange;

        var merged = layers.MergeDown();

        Assert.Equal('A', (char)merged[0, 0].Rune.Value);
    }

    [Fact]
    public void MergeDown_UsesHighestZLayer()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: null);
        layers.GetLayer(5)[0, 0] = new Cell(new Rune('B'), foreground: null, background: null);
        layers.GetLayer(10)[0, 0] = new Cell(new Rune('C'), foreground: null, background: null);

        var merged = layers.MergeDown();
        Assert.Equal('C', (char)merged[0, 0].Rune.Value);
    }

    [Fact]
    public void MergeDown_TopTransparentBackgroundWithGlyphOverlaysLower()
    {
        var layers = new LayeredCellBuffer(width: 1, height: 1);

        layers.BaseLayer[0, 0] = new Cell(new Rune('A'), foreground: null, background: null);

        var top = layers.GetLayer(1);
        top[0, 0] = new Cell(new Rune('B'), foreground: null, background: null);

        var merged = layers.MergeDown();

        Assert.Equal('B', (char)merged[0, 0].Rune.Value);
        Assert.False(merged[0, 0].Background.HasValue);
    }
}

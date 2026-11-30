using AngleSharp.Dom;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlAnimationTests
{
    private sealed class Clock : TimeProvider
    {
        public override long TimestampFrequency => 1000;
        public long Milliseconds { get; set; }
        public override long GetTimestamp() => Milliseconds;
    }

    [Fact]
    public async Task StaggeredBackgroundKeyframesMoveWithoutInputAndSurviveResize()
    {
        var clock = new Clock();
        using var page = await new HtmlTerminalRenderer { AnimationClock = clock }.OpenAsync("""
            <style>*{margin:0}
            @keyframes glow {from,to{background-color:#000}50%{background-color:#fff}}
            span{animation:glow 1s linear infinite} #second{animation-delay:-500ms}</style>
            <span>A</span><span id=second>B</span>
            """, 12, 4);
        var first = page.Render();
        Assert.Equal(new RgbaColor(0, 0, 0), first[0, 0].Background);
        Assert.Equal(new RgbaColor(255, 255, 255), first[1, 0].Background);
        Assert.False(page.AnimationFrameDue);
        clock.Milliseconds = 250;
        Assert.True(page.AnimationFrameDue);
        Assert.Equal(new RgbaColor(128, 128, 128), page.RenderViewport(0).Frame[0, 0].Background);
        clock.Milliseconds = 500;
        page.Resize(9, 3);
        var next = page.Render();
        Assert.Equal(first[0, 0].Background, next[1, 0].Background);
        Assert.Equal(first[1, 0].Background, next[0, 0].Background);
    }

    [Fact]
    public async Task FiniteAnimationPausesResumesAndStopsAfterItsLastFrame()
    {
        var clock = new Clock();
        using var page = await new HtmlTerminalRenderer { AnimationClock = clock }.OpenAsync("""
            <style>*{margin:0} @keyframes fade{from{color:black}to{color:white}}
            span{animation:fade 1s linear 200ms forwards}
            .paused{animation-play-state:paused}</style><span>x</span>
            """, 12, 4);
        var span = page.Document.QuerySelector("span")!;
        Assert.Equal(new RgbaColor(255, 255, 255), page.Render()[0, 0].Foreground);
        clock.Milliseconds = 700;
        span.ClassName = "paused";
        var midpoint = page.Render()[0, 0].Foreground;
        Assert.Equal(new RgbaColor(128, 128, 128), midpoint);
        clock.Milliseconds = 1700;
        Assert.False(page.AnimationFrameDue);
        span.ClassName = "";
        Assert.Equal(midpoint, page.Render()[0, 0].Foreground);
        clock.Milliseconds = 2200;
        Assert.Equal(new RgbaColor(255, 255, 255), page.Render()[0, 0].Foreground);
        clock.Milliseconds = 3000;
        Assert.False(page.AnimationFrameDue);
    }

    [Fact]
    public async Task InlineChildrenInheritAnimatedColorAndKeepExplicitOverrides()
    {
        var clock = new Clock();
        using var page = await new HtmlTerminalRenderer { AnimationClock = clock }.OpenAsync("""
            <style>*{margin:0} @keyframes heat{from{color:black}to{color:white}}
            p{color:red;animation:heat 1s linear infinite}</style>
            <p><b><i>A</i></b><b style="color:red">B</b></p>
            """, 8, 3);
        page.Render();
        clock.Milliseconds = 500;
        var frame = page.Render();
        Assert.Equal(new RgbaColor(128, 128, 128), frame[0, 0].Foreground);
        Assert.Equal(new RgbaColor(255, 0, 0), frame[1, 0].Foreground);
    }

    [Theory]
    [InlineData("color:red!important", "color:white")]
    [InlineData("color:red", "transform:rotate(360deg)")]
    public async Task StaticOrUnsupportedPaintStaysIdle(string underlying, string keyframe)
    {
        var clock = new Clock();
        using var page = await new HtmlTerminalRenderer { AnimationClock = clock }.OpenAsync(
            $"<style>*{{margin:0}}@keyframes a{{to{{{keyframe}}}}} span{{animation:a 1s linear infinite;{underlying}}}</style><span>X</span>", 8, 4);
        Assert.Equal(new RgbaColor(255, 0, 0), page.Render()[0, 0].Foreground);
        clock.Milliseconds = 500;
        Assert.False(page.AnimationFrameDue);
    }
}

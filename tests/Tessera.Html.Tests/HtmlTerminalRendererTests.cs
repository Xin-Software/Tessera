using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlTerminalRendererTests
{
    private readonly HtmlTerminalRenderer _renderer = new();

    private Task<CellBuffer> Render(string fragment, int width = 20, int height = 10) =>
        _renderer.RenderAsync("<style>* {margin:0}</style>" + fragment, width, height);

    private static string Row(CellBuffer frame, int y) => string.Concat(
        Enumerable.Range(0, frame.Width).Select(x => frame[x, y].Rune.ToString())).TrimEnd();

    [Fact]
    public async Task CascadeAndInlineContentSurviveTheWholePipeline()
    {
        var frame = await Render("""
            <style>.note { color: red } #note {color: #123456} .hide {display:none}</style>
            <div class="note" id="note">A <strong>B</strong><i style="color:blue">C</i>&amp;D<br>next</div>
            <div class="hide">hidden</div><script>hidden</script><div>last</div>
            """);
        Assert.Equal("A BC&D", Row(frame, 0));
        Assert.Equal("next", Row(frame, 1));
        Assert.Equal("last", Row(frame, 2));
        Assert.Equal(new RgbaColor(0x12, 0x34, 0x56), frame[2, 0].Foreground);
        Assert.Equal(TextStyle.Bold, frame[2, 0].Style);
        Assert.Equal(new RgbaColor(0, 0, 255), frame[3, 0].Foreground);
        Assert.Equal(TextStyle.Italic, frame[3, 0].Style);
    }

    [Fact]
    public async Task WidthInsetsAndUnicodeWrappingUseTerminalCells()
    {
        var frame = await Render("""
            <div style="width:32px;padding:0 8px;border:1px solid red;background:#abcdef">ab😀de</div>
            <div>end</div>
            """);
        Assert.Equal("┌──────┐", Row(frame, 0));
        Assert.Equal("│ ab😀d │", Row(frame, 1));
        Assert.Equal("│ e    │", Row(frame, 2));
        Assert.Equal("└──────┘", Row(frame, 3));
        Assert.Equal("end", Row(frame, 4));
        Assert.Equal(new RgbaColor(0xab, 0xcd, 0xef), frame[2, 1].Background);
    }

    [Fact]
    public async Task FlexWrapAccountsForGapAndReflowsOnResize()
    {
        const string html = "<section style='display:flex;flex-wrap:wrap;gap:16px'><b>abc</b><b>def</b></section>";
        var narrow = await Render(html, 7);
        Assert.Equal("abc", Row(narrow, 0));
        Assert.Equal("def", Row(narrow, 2));
        Assert.Equal("abc  def", Row(await Render(html, 8), 0));
    }

    [Fact]
    public async Task GridMeasuresWrappedRowsAndLeavesRoomForFollowingBlocks()
    {
        var frame = await Render("""
            <div style="display:grid;grid-template-columns:repeat(2, 1fr);column-gap:16px">
                <span>abcdef</span><span>right</span><span>next</span>
            </div><div>end</div>
            """, 12);
        Assert.Equal("abcde  right", Row(frame, 0));
        Assert.Equal("f", Row(frame, 1));
        Assert.Equal("next", Row(frame, 2));
        Assert.Equal("end", Row(frame, 3));
    }

    [Fact]
    public async Task BodyBackgroundAndColorVariablesReachTheViewport()
    {
        var frame = await Render("""
            <body style="background:#203040;--ink:#d4e5f6">
              <span style="color:var(--ink)">A</span><span style="color:var(--missing,rgb(255,0,0))">B</span>
            </body>
            """);
        Assert.Equal(new RgbaColor(0xd4, 0xe5, 0xf6), frame[0, 0].Foreground);
        Assert.Equal(new RgbaColor(255, 0, 0), frame[1, 0].Foreground);
        Assert.Equal(new RgbaColor(0x20, 0x30, 0x40), frame[19, 9].Background);
    }

    [Fact]
    public async Task MediaQueriesUseTheTerminalViewport()
    {
        const string html = "<style>@media (max-width: 80px) { .wide { display:none } }</style><div class=wide>wide</div><div>text</div>";
        Assert.Equal("text", Row(await Render(html, 10), 0));
        Assert.Equal("wide", Row(await Render(html, 20), 0));
    }

    [Fact]
    public async Task FileRenderingLoadsRelativeStylesheetInCascadeOrder()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "sample.html");
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "theme.css"), ".title {color:#987654}");
            await File.WriteAllTextAsync(path, "<link rel='stylesheet' href='./theme.css'><body style='margin:0'><div class='title'>Hi</div>");
            var frame = await _renderer.RenderFileAsync(path, 8, 2);
            Assert.Equal("Hi", Row(frame, 0));
            Assert.Equal(new RgbaColor(0x98, 0x76, 0x54), frame[0, 0].Foreground);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task FileRenderingIgnoresNonLocalStylesheetUri()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "sample.html");
            await File.WriteAllTextAsync(path, "<link rel='stylesheet' href='file://example.invalid/theme.css'><body style='margin:0'><div style='color:#112233'>Hi</div>");
            var frame = await _renderer.RenderFileAsync(path, 8, 2);
            Assert.Equal("Hi", Row(frame, 0));
            Assert.Equal(new RgbaColor(0x11, 0x22, 0x33), frame[0, 0].Foreground);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task FileRenderingIgnoresMalformedStylesheetUri()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "sample.html");
            await File.WriteAllTextAsync(path, "<link rel='stylesheet' href='file://['><body style='margin:0'><div style='color:#112233'>Hi</div>");
            var frame = await _renderer.RenderFileAsync(path, 8, 2);
            Assert.Equal("Hi", Row(frame, 0));
            Assert.Equal(new RgbaColor(0x11, 0x22, 0x33), frame[0, 0].Foreground);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}

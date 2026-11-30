using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Tessera.Core.Surface;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class BrowserLayoutTests
{
    private static string Row(CellBuffer frame, int y) =>
        string.Concat(Enumerable.Range(0, frame.Width).Select(x => frame[x, y].Rune.ToString())).TrimEnd();

    private static Task<HtmlTerminalSession> Open(string markup, int width, int height = 10) =>
        new HtmlTerminalRenderer().OpenAsync("<style>*{margin:0;padding:0;border:0}</style>" + markup, width, height);

    [Fact]
    public async Task RemoteSheetsRespectBaseCascadeAndMediaAcrossResize()
    {
        var calls = new ConcurrentBag<string>();
        using var client = new HttpClient(new Handler(async (request, token) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            calls.Add(path);
            if (path == "/assets/first") await Task.Delay(25, token);
            return path switch
            {
                "/assets/first" => Css(".label{color:red}"),
                "/assets/second" => Css(".label{color:blue}@media (width <= 80px){.wide{display:none}}"),
                "/assets/conditional" => Css(".conditional{display:none}"),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
        }));
        using var session = await new HtmlTerminalRenderer(client).OpenAsync("""
            <base href="/assets/"><style>*{margin:0}</style>
            <link rel=stylesheet href=first><link rel=stylesheet href=second>
            <link rel=stylesheet media="(80px >= width)" href=conditional><link rel=stylesheet href=missing>
            <script src=script></script><link rel=stylesheet href="file:///tmp/local.css">
            <div class=label>result</div><div class=wide>wide</div><div class=conditional>condition</div>
            """, new Uri("https://example.test/page"), 10, 5);
        var narrow = session.Render();
        Assert.Equal(new RgbaColor(0, 0, 255), narrow[0, 0].Foreground);
        Assert.Empty(Row(narrow, 1));
        session.Resize(11, 5);
        var wide = session.Render();
        Assert.Equal("wide", Row(wide, 1));
        Assert.Equal("condition", Row(wide, 2));
        Assert.Equal(new[] { "/assets/conditional", "/assets/first", "/assets/missing", "/assets/second" }, calls.Order());
    }

    [Theory]
    [InlineData("flex", "16px", "A   B", 2)]
    [InlineData("inline-flex", "16px", "A   B", 2)]
    [InlineData("grid", "16px", "A   B", 2)]
    [InlineData("inline-grid", "16px", "A   B", 2)]
    [InlineData("flex", "32px 8px", "A  B", 3)]
    [InlineData("inline-flex", "32px 8px", "A  B", 3)]
    [InlineData("grid", "32px 8px", "A  B", 3)]
    [InlineData("inline-grid", "32px 8px", "A  B", 3)]
    public async Task FlexAndGridGapsPositionItems(string display, string gap, string firstRow, int thirdItemRow)
    {
        using var session = await Open($"""
            <section style="display:{display};width:48px;flex-wrap:wrap;grid-template-columns:repeat(2,16px);gap:{gap}">
                <span style="width:16px">A</span><span style="width:16px">B</span><span style="width:16px">C</span>
            </section>
            """, 12);
        var frame = session.Render();

        Assert.Equal(firstRow, Row(frame, 0));
        Assert.Equal("C", Row(frame, thirdItemRow));
    }

    [Fact]
    public async Task GapDoesNotAddSpaceToOrdinaryBlocksOrInlineContent()
    {
        using var session = await Open("""
            <section style="gap:32px 16px">
                <div>A<span style="gap:32px 16px">B</span></div><div>C</div>
            </section>
            """, 12);
        var frame = session.Render();

        Assert.Equal("AB", Row(frame, 0));
        Assert.Equal("C", Row(frame, 1));
    }

    [Fact]
    public async Task InlineTextAndControlsKeepTheirInkWithoutBoxSpacing()
    {
        using var session = await Open("""
            <style>
            span{width:64px;margin-left:32px;padding-right:32px;color:#f60;background:#224466}
            input{display:inline;width:64px;margin-left:32px}
            </style>
            <div>A<span><b>B</b></span><input value="C">D</div>
            """, 16);
        var frame = session.Render();

        Assert.Equal("AB[C]D", Row(frame, 0));
        Assert.Equal(new RgbaColor(255, 102, 0), frame[1, 0].Foreground);
        Assert.Equal(new RgbaColor(34, 68, 102), frame[1, 0].Background);
        Assert.Equal(Tessera.Core.Text.TextStyle.Bold, frame[1, 0].Style);
    }

    [Fact]
    public async Task InlineBoxesWrapAsUnitsAndKeepSurroundingText()
    {
        using var session = await Open("""
            <div>A <button style="width:32px">OK</button> <input type=submit value=Next> Z</div>
            """, 18);
        Assert.Equal("A OK   Next Z", Row(session.Render(), 0));
        session.Resize(8, 5);
        var frame = session.Render();
        Assert.Contains("OK", Row(frame, 0));
        Assert.Contains("Next Z", Row(frame, 1));
        Assert.Equal(0, Row(frame, 1).IndexOf("Next", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TableTracksAreSharedAcrossGroupsAndColspanAndResize()
    {
        using var session = await Open("""
            <table><thead><tr><td>No</td><td>Title</td></tr></thead>
            <tbody><tr><td>1</td><td>long headline</td></tr>
            <tr><td colspan=2>metadata</td></tr><tr><td>22</td><td>end</td></tr></tbody></table>
            """, 16);
        var frame = session.RenderViewport(0).Frame;
        Assert.Equal("No Title", Row(frame, 0));
        Assert.Equal("1  long headline", Row(frame, 1));
        Assert.Equal("metadata", Row(frame, 2));
        session.Resize(8, 10);
        frame = session.RenderViewport(0).Frame;
        Assert.Equal("No Title", Row(frame, 0));
        Assert.Equal("1  long", Row(frame, 1));
        Assert.Contains(Enumerable.Range(0, 10), y => Row(frame, y) == "metadata");
        Assert.Contains(Enumerable.Range(0, 10), y => Row(frame, y) == "22 end");
    }

    [Fact]
    public async Task FloatRunsWrapClearAndKeepRightFloatsInSourceLineOrder()
    {
        using var session = await Open("""
            <style>i{display:block;float:right;width:32px}</style>
            <i>A</i> <i>B</i> <i>C</i><i style="clear:right">D</i><div>end</div>
            """, 10);
        var frame = session.Render();
        Assert.Equal("  B   A", Row(frame, 0));
        Assert.Equal("      C", Row(frame, 1));
        Assert.Equal("      D", Row(frame, 2));
        Assert.Equal("end", Row(frame, 3));
    }

    [Fact]
    public async Task TabRevealsTheWrappedInlineControlAndEnterActivatesIt()
    {
        using var session = await Open("<div>first line<br>next line<br>A <button id=go>Send now</button></div>", 9, 2);
        var clicked = false;
        session.Document.QuerySelector("button")!.AddEventListener("click", (_, _) => clicked = true);
        session.HandleKey(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        var focused = session.Document.ActiveElement;
        Assert.Equal("go", focused?.Id);
        var (frame, top) = session.RenderViewport(0, focused);
        Assert.True(top > 0);
        Assert.Contains(Enumerable.Range(0, frame.Height), y => Row(frame, y).Contains("Send now"));
        session.HandleKey(new KeyPressEvent(ConsoleKey.Enter, '\r', 0));
        Assert.True(clicked);
    }

    [Fact]
    public async Task FocusRevealUsesTheCurrentParagraphContentAndViewportWidth()
    {
        using var session = await Open("<p><span>one two three </span><a href='#end'>go</a></p>", 6, 2);
        session.HandleKey(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        var focused = session.Document.ActiveElement;
        Assert.Equal("a", focused?.LocalName);

        var (narrow, narrowTop) = session.RenderViewport(0, focused);
        Assert.True(narrowTop > 0);
        Assert.Equal("go", Row(narrow, 1));

        session.Resize(20, 2);
        var (wide, wideTop) = session.RenderViewport(0, focused);
        Assert.Equal(0, wideTop);
        Assert.Equal("one two three go", Row(wide, 0));

        session.Document.QuerySelector("span")!.TextContent = "hi ";
        session.Resize(6, 2);
        var (updated, updatedTop) = session.RenderViewport(0, focused);
        Assert.Equal(0, updatedTop);
        Assert.Equal("hi go", Row(updated, 0));
    }

    [Fact]
    public async Task LegacyTableColorsAndWidthHonorAuthorOverrides()
    {
        using var page = await Open("""
            <center><table width="50%" bgcolor="#eeeecc"><tr>
            <td bgcolor="#ff6600">X</td><td bgcolor="#ffffff" style="background-color:transparent">Y</td>
            </tr></table></center>
            """, 20);
        var frame = page.Render();
        Assert.Equal("     X Y", Row(frame, 0));
        Assert.Equal(new RgbaColor(255, 102, 0), frame[5, 0].Background);
        Assert.Equal(new RgbaColor(238, 238, 204), frame[7, 0].Background);
    }

    [Fact]
    public async Task OversizedStylesheetDoesNotPreventRenderingLaterSheets()
    {
        using var client = new HttpClient(new Handler((request, _) => Task.FromResult(
            request.RequestUri!.AbsolutePath == "/large" ? Css(new string(' ', 1024 * 1024) + "b{display:none}") :
                Css("b{color:red}"))));
        using var session = await new HtmlTerminalRenderer(client).OpenAsync(
            "<style>*{margin:0}</style><link rel=stylesheet href=/large><link rel=stylesheet href=/small><b>ok</b>",
            new Uri("https://example.test/"), 6, 2);
        var frame = session.Render();
        Assert.Equal("ok", Row(frame, 0));
        Assert.Equal(new RgbaColor(255, 0, 0), frame[0, 0].Foreground);
    }

    private static HttpResponseMessage Css(string text) => new(HttpStatusCode.OK)
        { Content = new StringContent(text, Encoding.UTF8, "text/css") };

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            respond(request, token);
    }
}

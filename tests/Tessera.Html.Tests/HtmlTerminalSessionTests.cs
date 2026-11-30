using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Dom.Events;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlTerminalSessionTests
{
    private static Task<HtmlTerminalSession> Open(string html) =>
        new HtmlTerminalRenderer().OpenAsync("<style>* {margin:0}</style>" + html, 24, 8);

    private static bool Press(HtmlTerminalSession session, ConsoleKey key, char ch = '\0', ConsoleModifiers modifiers = 0) =>
        session.HandleKey(new KeyPressEvent(key, ch, modifiers));

    private static string Lines(CellBuffer frame) => string.Join("\n", Enumerable.Range(0, frame.Height).Select(y =>
        string.Concat(Enumerable.Range(0, frame.Width).Select(x => frame[x, y].Rune.ToString())).TrimEnd()));

    [Theory]
    [InlineData("blur", false)]
    [InlineData("blur", true)]
    [InlineData("focusout", false)]
    [InlineData("focusout", true)]
    public async Task FocusTargetInvalidatedDuringBlurIsNotFocused(string eventName, bool remove)
    {
        using var session = await Open("<button id=a>A</button><button id=b>B</button>");
        var a = (IHtmlElement)session.Document.QuerySelector("#a")!;
        var b = (IHtmlElement)session.Document.QuerySelector("#b")!;
        a.AddEventListener(eventName, (_, _) =>
        {
            if (remove) b.Remove();
            else b.SetAttribute("disabled", "");
        });
        Assert.True(session.Focus(a));
        Assert.False(session.Focus(b));
        Assert.False(b.IsFocused);
    }

    [Theory]
    [InlineData("blur")]
    [InlineData("focusout")]
    public async Task FocusRedirectedDuringBlurDoesNotLoseItsFocusOutTransition(string eventName)
    {
        using var session = await Open("<button id=a>A</button><button id=b>B</button><button id=c>C</button>");
        var a = (IHtmlElement)session.Document.QuerySelector("#a")!;
        var b = (IHtmlElement)session.Document.QuerySelector("#b")!;
        var c = (IHtmlElement)session.Document.QuerySelector("#c")!;
        var events = new List<string>();
        foreach (var name in new[] { "blur", "focusout" })
            a.AddEventListener(name, (_, _) => events.Add("a-" + name));
        foreach (var name in new[] { "focus", "focusin", "focusout" })
            c.AddEventListener(name, (_, _) => events.Add("c-" + name));
        a.AddEventListener(eventName, (_, _) => session.Focus(c));
        Assert.True(session.Focus(a));
        session.Focus(b);
        Assert.True(c.IsFocused);
        var expected = eventName == "blur"
            ? new[] { "a-blur", "c-focus", "c-focusin", "a-focusout" }
            : new[] { "a-blur", "a-focusout", "c-focus", "c-focusin" };
        Assert.Equal(expected, events);
    }

    [Fact]
    public async Task CancelledKeyDownStillReleasesOnBodyWithoutFocus()
    {
        using var session = await Open("<p>Content</p>");
        var body = session.Document.Body!;
        var events = new List<string>();
        body.AddEventListener("keydown", (_, e) => { events.Add("down"); e.Cancel(); });
        body.AddEventListener("keyup", (_, e) => { Assert.Same(body, e.OriginalTarget); events.Add("up"); });
        Press(session, ConsoleKey.A, 'a');
        Assert.Equal(["down", "up"], events);
    }

    [Fact]
    public async Task ActivatingAnUncancelledLinkUsesTheDocumentBaseUrl()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync(
            "<base href='../notes/'><a href='two.html'>Next</a>", new Uri("https://example.test/site/pages/one.html"), 24, 8);
        var visited = new List<string>();
        session.LinkActivated += visited.Add;
        var link = session.Document.QuerySelector("a")!;
        bool cancel = true;
        link.AddEventListener("click", (_, click) => { if (cancel) click.Cancel(); });
        Press(session, ConsoleKey.Tab);
        Press(session, ConsoleKey.Enter);
        Assert.Empty(visited);
        cancel = false;
        Press(session, ConsoleKey.Enter);
        Assert.Equal(["https://example.test/site/notes/two.html"], visited);
    }

    [Theory]
    [InlineData(ConsoleKey.Enter)]
    [InlineData(ConsoleKey.Spacebar)]
    public async Task SearchButtonSubmitsSuccessfulControlsToItsResolvedGetAction(ConsoleKey key)
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <base href="/site/"><form id=f action="other" method=post>
            <input autofocus type=search name=q><input type=hidden name=lang value=en>
            <button name=go value=find formaction="search?stale=yes#hits" formmethod=get>Search</button>
            <input type=submit name=lucky><fieldset disabled><input name=off value=no></fieldset>
            <input type=checkbox name=off><input type=checkbox checked name=tag value=one>
            </form><input form=f name=tag value=two>
            """, new Uri("https://example.test/home"), 40, 10);
        var requests = new List<HtmlFormSubmitEvent>();
        session.FormSubmitted += requests.Add;
        foreach (var ch in "café & tea") Press(session, ConsoleKey.A, ch);
        Press(session, ConsoleKey.Tab);
        Press(session, key);
        var submitted = Assert.Single(requests);
        Assert.Same(session.Document.QuerySelector("button"), submitted.Submitter);
        Assert.Equal("https://example.test/site/search?q=caf%C3%A9+%26+tea&lang=en&go=find&tag=one&tag=two#hits",
            submitted.GetNavigationAddress()?.AbsoluteUri);
    }

    [Fact]
    public async Task EnterInSearchFieldHonorsCancellationAndTheDefaultSubmitter()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync(
            "<form action='/search'><input autofocus name=q><input type=submit name=go value=Search><button>Other</button></form>",
            new Uri("https://example.test/"), 40, 10);
        var events = new List<string>();
        string? cancel = "click";
        var button = session.Document.QuerySelector("[type=submit]")!;
        button.AddEventListener("click", (_, e) => { events.Add("click"); if (cancel == "click") e.Cancel(); });
        session.Document.AddEventListener("submit", (_, e) => { events.Add("submit"); if (cancel == "submit") e.Cancel(); });
        session.FormSubmitted += e => events.Add(e.GetNavigationAddress()!.AbsoluteUri);
        Press(session, ConsoleKey.Enter);
        cancel = "submit";
        Press(session, ConsoleKey.Enter);
        cancel = null;
        Press(session, ConsoleKey.Enter);
        button.SetAttribute("disabled", "");
        Press(session, ConsoleKey.Enter);
        Assert.Equal(["click", "click", "submit", "click", "submit", "https://example.test/search?q=&go=Search"], events);
    }

    [Fact]
    public async Task SingleFieldImplicitSubmitValidatesAndKeepsPostValuesOutOfTheUrl()
    {
        using var session = await Open("<form method=post><input required autofocus name=q></form>");
        var submissions = new List<HtmlFormSubmitEvent>();
        session.FormSubmitted += submissions.Add;
        Press(session, ConsoleKey.Enter);
        Assert.Empty(submissions);
        Press(session, ConsoleKey.A, 'a');
        Press(session, ConsoleKey.Enter);
        var submission = Assert.Single(submissions);
        Assert.Null(submission.Submitter);
        Assert.Equal("post", submission.Method);
        Assert.Null(submission.GetNavigationAddress());
    }

    [Fact]
    public async Task ScrollClampsToContentAndRevealsAnInlineLinkInWrappedText()
    {
        using var session = await Open("<div>header</div><div>aaaa bbbb cccc dddd eeee <a href='#end'>link</a></div><div>end</div>");
        session.Resize(5, 3);
        var reveal = session.Document.QuerySelector("a");
        var (frame, top) = session.RenderViewport(0, reveal);
        Assert.True(top > 0);
        Assert.Contains("link", Lines(frame));
        var (last, bottom) = session.RenderViewport(int.MaxValue);
        Assert.True(bottom >= top);
        Assert.Equal("end", Lines(last).Split('\n')[^1]);
        Assert.StartsWith("heade", Lines(session.RenderViewport(-10).Frame));
        session.Resize(40, 10);
        Assert.Equal(0, session.RenderViewport(bottom).Top);
    }

    [Fact]
    public async Task ScrollKeepsPercentageBoxHeightStableWhenPageExceedsViewport()
    {
        using var session = await Open("<div style='height:100%'>top</div><div>bottom</div>");
        session.Resize(12, 4);
        var (frame, top) = session.RenderViewport(int.MaxValue);
        Assert.Equal(1, top);
        Assert.EndsWith("bottom", Lines(frame));
    }

    [Fact]
    public async Task FileSessionRetainsDocumentListenersAndInputAcrossResize()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "page.html");
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "page.css"), "@media(max-width:100px){.wide{display:none}}");
            await File.WriteAllTextAsync(path, "<link rel=stylesheet href='page.css'><div class=wide>wide</div><input><button>focus</button>");
            using var session = await new HtmlTerminalRenderer().OpenFileAsync(path, 30, 8);
            var doc = session.Document;
            var input = (IHtmlInputElement)doc.QuerySelector("input")!;
            var button = (IHtmlButtonElement)doc.QuerySelector("button")!;
            int clicks = 0;
            button.AddEventListener("click", (_, _) => { clicks++; input.DoFocus(); });
            Assert.True(session.Focus(button));
            Press(session, ConsoleKey.Enter);
            Assert.Equal(1, clicks);
            Assert.Same(input, doc.ActiveElement);
            Press(session, ConsoleKey.Q, 'q');
            Assert.Contains("wide", Lines(session.Render()));
            File.Delete(path);
            session.Resize(10, 8);
            var text = Lines(session.Render());
            Assert.DoesNotContain("wide", text);
            Assert.Contains("[q", text);
            Assert.Same(input, doc.QuerySelector("input"));
            Assert.Same(input, doc.ActiveElement);
            Assert.Equal(1, input.SelectionEnd);
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task TabOrderFiltersUnavailableElementsAndWrapsInBothDirections()
    {
        using var session = await Open("""
            <input disabled><div style="display:none"><button>hidden</button></div>
            <input type=hidden><span inert><button>inert</button></span><a>no link</a>
            <a href="#here" id="link">link</a><button tabindex=2 id=two>two</button>
            <div tabindex=-1 id=manual>outside tab order</div><input tabindex=1 id=one>
            """);
        var doc = session.Document;
        foreach (var expected in new[] { "one", "two", "link", "one" })
        {
            Press(session, ConsoleKey.Tab);
            Assert.Equal(expected, doc.ActiveElement?.Id);
        }
        Press(session, ConsoleKey.Tab, modifiers: ConsoleModifiers.Shift);
        Assert.Equal("link", doc.ActiveElement?.Id);
        Assert.True(session.Focus((IHtmlElement)doc.QuerySelector("#manual")!));
        Press(session, ConsoleKey.Tab);
        Assert.Equal("one", doc.ActiveElement?.Id);
        Assert.False(session.Focus((IHtmlElement)doc.QuerySelector("[disabled]")!));
        doc.ActiveElement!.Remove();
        Press(session, ConsoleKey.Tab);
        Assert.Equal("two", doc.ActiveElement?.Id);
    }

    [Fact]
    public async Task FocusUpdatesBothDomEventsAndInlineCssWithoutMovingAdjacentText()
    {
        using var session = await Open("<style>a:focus{color:#ff0000}</style><a href='#a'>A</a><a href='#b'>B</a>");
        var links = session.Document.QuerySelectorAll("a");
        var events = new List<string>();
        foreach (var link in links)
            foreach (var name in new[] { "focus", "blur" })
                link.AddEventListener(name, (_, _) => events.Add(name + link.TextContent));
        Press(session, ConsoleKey.Tab);
        Press(session, ConsoleKey.Tab);
        var frame = session.Render();
        Assert.StartsWith("AB", Lines(frame));
        Assert.Equal(new RgbaColor(255, 0, 0), frame[1, 0].Foreground);
        Assert.NotEqual(frame[0, 0].Foreground, frame[1, 0].Foreground);
        Assert.True(frame[1, 0].Style.HasFlag(TextStyle.Inverse));
        Assert.Equal(new[] { "focusA", "blurA", "focusB" }, events);
    }

    [Fact]
    public async Task EditingUsesLiveValueSelectionAndCancelableKeysAndCommitsOnce()
    {
        using var session = await Open("<input autofocus value='A😀B'><button>Next</button>");
        var input = (IHtmlInputElement)session.Document.QuerySelector("input")!;
        var events = new List<string>();
        foreach (var name in new[] { "input", "change" })
            input.AddEventListener(name, (_, _) => events.Add(name + ":" + input.Value));
        input.AddEventListener("keydown", (_, ev) => { if (((KeyboardEvent)ev).Key == "x") ev.Cancel(); });
        Assert.Same(input, session.Document.ActiveElement);
        Press(session, ConsoleKey.End);
        Press(session, ConsoleKey.LeftArrow);
        Press(session, ConsoleKey.Backspace);
        Assert.Equal("AB", input.Value);
        Press(session, ConsoleKey.X, 'x');
        Press(session, ConsoleKey.Q, 'q');
        Assert.Equal("AqB", input.Value);
        Press(session, ConsoleKey.Enter);
        Press(session, ConsoleKey.Tab);
        Assert.Equal(new[] { "input:AB", "input:AqB", "change:AqB" }, events);
        Assert.Equal("A😀B", input.GetAttribute("value"));
    }

    [Fact]
    public async Task CheckboxSharesItsLabelsLineAndHighlightsOnlyTheFocusedMarker()
    {
        using var session = await Open("""
            <style>body { background-color: #13222c; color: #e9f2ee }</style>
            <input id=pause type=checkbox> <label for=pause>Pause animation</label>
            """);
        var frame = session.Render();
        Assert.StartsWith("[ ] Pause animation\n", Lines(frame));
        Assert.Equal(new RgbaColor(0x13, 0x22, 0x2c), frame[0, 0].Background);
        Press(session, ConsoleKey.Tab);
        Press(session, ConsoleKey.Spacebar, ' ');
        frame = session.Render();
        Assert.StartsWith("[x] Pause animation\n", Lines(frame));
        Assert.True(frame[1, 0].Style.HasFlag(TextStyle.Inverse));
        Assert.False(frame[4, 0].Style.HasFlag(TextStyle.Inverse));
    }

    [Fact]
    public async Task CheckboxClickCanBeCanceledAndItsStateIsPainted()
    {
        using var session = await Open("<input type=checkbox autofocus>");
        var input = (IHtmlInputElement)session.Document.QuerySelector("input")!;
        var events = new List<string>();
        bool cancel = true;
        input.AddEventListener("click", (_, ev) => { events.Add("click"); if (cancel) ev.Cancel(); });
        input.AddEventListener("input", (_, _) => events.Add("input"));
        input.AddEventListener("change", (_, _) => events.Add("change"));
        Press(session, ConsoleKey.Spacebar, ' ');
        Assert.False(input.IsChecked);
        cancel = false;
        Press(session, ConsoleKey.Spacebar, ' ');
        Assert.True(input.IsChecked);
        Assert.Contains("[x]", Lines(session.Render()));
        Assert.Equal(new[] { "click", "click", "input", "change" }, events);
    }

    [Fact]
    public async Task LiveMutationRequestsFrameAndSessionsHaveIndependentLifetimes()
    {
        using var first = await Open("<p>original</p>");
        using var second = await Open("<p>original</p>");
        var invalidated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        first.Invalidated += () => invalidated.TrySetResult();
        first.Document.QuerySelector("p")!.TextContent = "new";
        await invalidated.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Contains("new", Lines(first.Render()));
        first.Dispose();
        Assert.Throws<ObjectDisposedException>(() => first.Render());
        Assert.Contains("original", Lines(second.Render()));
    }
}

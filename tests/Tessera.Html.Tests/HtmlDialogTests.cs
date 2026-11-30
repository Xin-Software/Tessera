using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlDialogTests
{
    private const string Page = """
        <style>* {margin:0} body {background:#204060}
        dialog {width:112px; padding:0; border:none; background:#ffffff; color:#000000}
        button {padding:0; border:none}</style>
        <div style="position:fixed;z-index:2147483647;left:120px;top:64px;background:#ff0000">Fixed marker</div>
        <div>Background</div><button id=o commandfor=d command=show-modal>Open</button>
        <div style="height:16px;width:8px"><dialog id=d><div>Dialog title</div>
        <button id=a>First</button><form method=dialog><button id=b value=yes autofocus>Accept</button></form>
        </dialog></div><div>Below</div>
        """;

    private static bool Key(HtmlTerminalSession session, ConsoleKey key, ConsoleModifiers mods = 0) =>
        session.HandleKey(new KeyPressEvent(key, '\0', mods));

    [Fact]
    public async Task FixedSubtreesStackByIndexAndSourceOrderAndStayPutWhenScrolling()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>*{margin:0}body{background:#123456}
            .layer {position:fixed;top:16px;left:16px;width:80px;height:16px;background:#004400}
            #front{z-index:5} #back{z-index:1} #nested{z-index:999} #under{z-index:-1;top:0}
            #last{z-index:5;right:8px;left:auto;bottom:16px;top:auto}</style>
            <div id=front class=layer><span>FRONT</span></div>
            <div id=back class=layer>BACK<div id=nested class=layer>NESTED</div></div>
            <div id=under class=layer>UNDER</div><div id=last class=layer>LAST</div>
            <div>A</div><div>B</div><div style="height:600px">C</div>
            """, 32, 10);
        var (frame, _) = session.RenderViewport(0);
        Assert.Contains("FRONT", frame.ToString());
        Assert.DoesNotContain("NESTED", frame.ToString());
        Assert.Contains("UNDER", frame.ToString());
        Assert.Equal('A', (char)frame[0, 0].Rune.Value);
        Assert.Equal('F', (char)frame[2, 1].Rune.Value);
        var (scrolled, top) = session.RenderViewport(8);
        Assert.Equal(8, top);
        Assert.Equal('F', (char)scrolled[2, 1].Rune.Value);
        Assert.Equal('L', (char)scrolled[21, 8].Rune.Value);
        session.Document.GetElementById("last")!.SetAttribute("style", "left:16px;top:16px");
        Assert.Contains("LAST", session.Render().ToString());
        Assert.DoesNotContain("FRONT", session.Render().ToString());
    }

    [Fact]
    public async Task ModalEscapesItsParentAndTrapsFocusUntilAnAcceptedClose()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync(Page, 44, 12);
        var doc = session.Document;
        var dialog = (IHtmlDialogElement)doc.GetElementById("d")!;
        var opener = (IHtmlElement)doc.GetElementById("o")!;
        var page = session.Render();
        Assert.DoesNotContain("Dialog title", page.ToString());
        Assert.Contains("Fixed marker", page.ToString());
        Assert.True(Key(session, ConsoleKey.Tab));
        Assert.Same(opener, doc.ActiveElement);
        Assert.True(Key(session, ConsoleKey.Enter));
        Assert.Same(doc.GetElementById("b"), doc.ActiveElement);
        var frame = session.Render();
        Assert.Contains("Dialog title", frame.ToString());
        Assert.DoesNotContain("Fixed marker", frame.ToString());
        Assert.Equal(new RgbaColor(16, 32, 48), frame[0, 0].Background);
        Assert.Equal(new RgbaColor(255, 255, 255), frame[15, 4].Background);
        Assert.False(session.Focus(opener));
        Assert.True(Key(session, ConsoleKey.Tab));
        Assert.Same(doc.GetElementById("a"), doc.ActiveElement);
        Assert.True(Key(session, ConsoleKey.Tab, ConsoleModifiers.Shift));
        Assert.Same(doc.GetElementById("b"), doc.ActiveElement);
        int closed = 0;
        dialog.AddEventListener("close", (_, _) => closed++);
        dialog.AddEventListener("cancel", (_, ev) => ev.Cancel());
        Assert.True(Key(session, ConsoleKey.Escape));
        Assert.True(dialog.Open);
        session.FormSubmitted += _ => throw new InvalidOperationException("Dialog forms must stay in the document");
        Assert.True(Key(session, ConsoleKey.Enter));
        Assert.False(dialog.Open);
        Assert.Equal("yes", dialog.ReturnValue);
        Assert.Equal(1, closed);
        Assert.Same(opener, doc.ActiveElement);
        Assert.Equal(page.ToString(), session.Render().ToString());
        Assert.False(Key(session, ConsoleKey.Escape));
    }

    [Fact]
    public async Task NestedDialogIsUppermostAndRemovalRestoresThePage()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <button id=o>Open</button><dialog id=d><button id=n>Outer</button>
            <dialog id=i><div>Inner</div></dialog></dialog>
            """, 40, 12);
        var doc = session.Document;
        var outer = (IHtmlDialogElement)doc.GetElementById("d")!;
        var inner = (IHtmlDialogElement)doc.GetElementById("i")!;
        Key(session, ConsoleKey.Tab);
        session.ShowModal(outer);
        session.ShowModal(inner);
        Assert.Same(inner, doc.ActiveElement);
        Assert.True(Key(session, ConsoleKey.Tab));
        Assert.Contains("Inner", session.Render().ToString());
        Assert.True(Key(session, ConsoleKey.Escape));
        Assert.False(inner.Open);
        Assert.True(outer.Open);
        Assert.Same(doc.GetElementById("n"), doc.ActiveElement);
        outer.Remove();
        session.Render();
        Assert.Same(doc.GetElementById("o"), doc.ActiveElement);
    }

    [Fact]
    public async Task ExplicitDialogSizePaintsTheEntirePanelAfterResize()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>dialog {width:50%;height:50%;padding:0;border:none;background:#2389aa}</style>
            <dialog>Hello</dialog>
            """, 40, 12);
        session.ShowModal((IHtmlDialogElement)session.Document.QuerySelector("dialog")!);
        var color = new RgbaColor(35, 137, 170);
        var frame = session.Render();
        Assert.Equal(color, frame[10, 3].Background);
        Assert.Equal(color, frame[29, 8].Background);
        Assert.NotEqual(color, frame[30, 8].Background);
        session.Resize(20, 8);
        frame = session.Render();
        Assert.Equal(color, frame[5, 2].Background);
        Assert.Equal(color, frame[14, 5].Background);
        Assert.NotEqual(color, frame[14, 6].Background);
    }

    [Fact]
    public async Task OverflowScrollAndFocusRevealStayInsideTheModal()
    {
        var rows = string.Concat(Enumerable.Range(0, 30).Select(i => $"<div>Line {i}</div>"));
        using var session = await new HtmlTerminalRenderer().OpenAsync(
            $"<style>*{{margin:0}}</style>{rows}<dialog><button>Start</button>{rows}<button>Finish</button></dialog>", 32, 8);
        var dialog = (IHtmlDialogElement)session.Document.QuerySelector("dialog")!;
        session.ShowModal(dialog);
        Assert.Contains("Start", session.RenderViewport(12).Frame.ToString());
        Assert.True(Key(session, ConsoleKey.PageDown));
        var (frame, top) = session.RenderViewport(12);
        Assert.DoesNotContain("Start", frame.ToString());
        Assert.Equal(12, top);
        Key(session, ConsoleKey.Tab);
        Assert.Contains("Finish", session.RenderViewport(12).Frame.ToString());
        session.Resize(20, 4);
        Assert.True(Key(session, ConsoleKey.Home));
        Assert.Contains("Start", session.RenderViewport(12).Frame.ToString());
    }
}

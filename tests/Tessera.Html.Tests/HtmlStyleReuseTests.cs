using AngleSharp.Css.Dom;
using AngleSharp.Html.Dom;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlStyleReuseTests
{
    [Fact]
    public async Task NestedElementsKeepInheritedAndExplicitColors()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>
                body { margin: 0; color: red; }
                .override { color: blue; }
                .override strong { color: lime; }
            </style>
            <div><span>A<span class="override">B<b>C</b><strong>D<i>E</i></strong></span>F</span></div>
            """, 20, 5);
        var red = new RgbaColor(255, 0, 0);
        var frame = session.Render();

        Assert.Equal(red, frame[0, 0].Foreground);
        Assert.Equal(new RgbaColor(0, 0, 255), frame[1, 0].Foreground);
        Assert.Equal(frame[1, 0].Foreground, frame[2, 0].Foreground);
        Assert.Equal(new RgbaColor(0, 255, 0), frame[3, 0].Foreground);
        Assert.Equal(frame[3, 0].Foreground, frame[4, 0].Foreground);
        Assert.Equal(red, frame[5, 0].Foreground);
    }

    [Fact]
    public async Task ExplicitInheritanceFindsBoxPropertyAcrossAncestorWithoutDeclaration()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>
                body { margin: 0; }
                section { width: 32px; }
                div { display: flex; }
                span { width: inherit; background-color: red; }
            </style>
            <section><div><span>X</span></div></section>
            """, 20, 5);

        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[3, 0].Background);
    }

    [Fact]
    public async Task SameTurnTextMutationUpdatesStylesOnAdjacentElement()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>
                body { margin: 0; }
                #probe { display: none; }
                #label { color: blue; }
                #probe:empty + #label { color: red; }
            </style>
            <span id="probe"></span><span id="label">Label</span>
            """, 20, 5);
        var probe = session.Document.QuerySelector("#probe")!;

        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[0, 0].Foreground);
        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[0, 0].Foreground);
        probe.TextContent = "ready";
        Assert.Equal(new RgbaColor(0, 0, 255), session.Render()[0, 0].Foreground);
        probe.TextContent = "";
        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[0, 0].Foreground);
    }

    [Fact]
    public async Task StylesheetRuleEditUpdatesInheritedCustomProperty()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>
                body { margin: 0; --ink: red; }
                span { color: var(--ink); }
            </style>
            <span>Label</span>
            """, 20, 5);
        var sheet = Assert.IsAssignableFrom<ICssStyleSheet>(Assert.Single(session.Document.StyleSheets));
        var body = Assert.IsAssignableFrom<ICssStyleRule>(sheet.Rules[0]);

        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[0, 0].Foreground);
        Assert.Equal(new RgbaColor(255, 0, 0), session.Render()[0, 0].Foreground);
        body.Style.SetProperty("--ink", "blue");
        Assert.Equal(new RgbaColor(0, 0, 255), session.Render()[0, 0].Foreground);
    }

    [Fact]
    public async Task WarmSessionKeepsViewportAndFocusStylesCurrent()
    {
        using var session = await new HtmlTerminalRenderer().OpenAsync("""
            <style>
                body { margin: 0; }
                a { color: blue; }
                a:focus { color: red; }
                @media (max-width: 80px) { a:focus { color: lime; } }
            </style>
            <a href="#target">Label</a>
            """, 20, 5);
        var link = (IHtmlElement)session.Document.QuerySelector("a")!;

        Assert.Equal(new RgbaColor(0, 0, 255), session.Render()[0, 0].Foreground);
        Assert.Equal(new RgbaColor(0, 0, 255), session.Render()[0, 0].Foreground);
        Assert.True(session.Focus(link));
        var focused = session.Render()[0, 0];
        Assert.Equal(new RgbaColor(255, 0, 0), focused.Foreground);
        Assert.True(focused.Style.HasFlag(TextStyle.Inverse));

        session.Resize(10, 5);
        Assert.Equal(new RgbaColor(0, 255, 0), session.Render()[0, 0].Foreground);
    }
}

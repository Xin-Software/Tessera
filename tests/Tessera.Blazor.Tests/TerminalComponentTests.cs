using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Tessera.Core.Interactivity.Events;
using Tessera.Examples.Blazor;
using Xunit;
using static Tessera.Blazor.Tests.ScreenReader;

namespace Tessera.Blazor.Tests;

public sealed class TerminalComponentTests
{
    [Fact]
    public async Task TaskTextAlignsWithRemoveButton()
    {
        await using var app = await OpenTasks();
        var screen = await Screen(app);
        Assert.True(screen.Split('\n').Any(line => line.Contains("Try the checkbox") && line.Contains("Remove")), screen);
    }

    [Fact]
    public async Task RemoveButtonsAlignAcrossTaskRows()
    {
        await using var app = await OpenTasks();
        await Key(app, ConsoleKey.Tab);
        foreach (var character in "Short") await Key(app, ConsoleKey.A, character);
        await Key(app, ConsoleKey.Enter, '\r');
        var rows = (await Screen(app)).Split('\n').Where(line => line.Contains("Remove")).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal(rows[0].IndexOf("Remove", StringComparison.Ordinal), rows[1].IndexOf("Remove", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PaletteValidatesAndAddsColorsThroughJavaScript()
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "swatch.js"));
        await using var app = await TesseraBlazorSession.OpenAsync<Tessera.Examples.JSInterop.App>(72, 24,
            services => services.AddTesseraJavaScriptModule("./swatch.js", script));
        await Key(app, ConsoleKey.Tab);
        foreach (var c in "bad!") await Key(app, ConsoleKey.A, c);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "Use 3 or 6 hex digits");
        for (var i = 0; i < 4; i++) await Key(app, ConsoleKey.Backspace, '\b');
        foreach (var c in "f80") await Key(app, ConsoleKey.A, c);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "RGB: 255, 136, 0");
        Assert.Contains("#FF8800", await Screen(app));
    }

    [Fact]
    public async Task PaletteSelectionRestoresColorAndRemovalClearsIt()
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "swatch.js"));
        await using var app = await TesseraBlazorSession.OpenAsync<Tessera.Examples.JSInterop.App>(72, 30,
            services => services.AddTesseraJavaScriptModule("./swatch.js", script));
        await Key(app, ConsoleKey.Tab);
        foreach (var c in "f80") await Key(app, ConsoleKey.A, c);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "RGB: 255, 136, 0");
        foreach (var c in "123456") await Key(app, ConsoleKey.A, c);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "RGB: 18, 52, 86");
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "RGB: 255, 136, 0");
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        await ExpectScreen(app, "No color selected");
        var screen = await Screen(app);
        Assert.DoesNotContain("#FF8800", screen);
        Assert.Contains("#123456", screen);
        await app.ResizeAsync(60, 24);
        Assert.Contains("#123456", await Screen(app));
    }

    private static Task<TesseraBlazorSession> OpenTasks() => TesseraBlazorSession.OpenAsync<App>(
        72, 32, services => services.AddScoped<TaskList>());

    private static Task<bool> Key(TesseraBlazorSession session, ConsoleKey key, char character = '\0') =>
        session.HandleKeyAsync(new KeyPressEvent(key, character, 0));



    [Fact]
    public async Task JavaScriptModuleUsesCapturedElementAndLiveDocumentPerSession()
    {
        const string script = """
            let calls = 0;
            export async function report(field, options) {
                await Promise.resolve();
                field.setAttribute("title", options.message);
                document.querySelector("#output").textContent = field.getAttribute("title") + field.value.trim();
                return { calls: ++calls, focused: document.activeElement === field };
            }
            """;
        Task<TesseraBlazorSession> Open() => TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./fixture.js", script));

        await using var first = await Open();
        await using var second = await Open();
        foreach (var session in new[] { first, second })
        {
            await Key(session, ConsoleKey.Tab);
            await Key(session, ConsoleKey.Enter, '\r');
            await ExpectScreen(session, "1 calls, focused True");
            Assert.Contains("ready", await Screen(session));
            await Key(session, ConsoleKey.X, 'x');
            Assert.Contains("Typed: x", await Screen(session));
        }
        await first.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', ConsoleModifiers.Shift));
        await Key(first, ConsoleKey.Enter, '\r');
        await ExpectScreen(first, "2 calls, focused True");
        Assert.Contains("readyx", await Screen(first));
    }

    [Fact]
    public async Task JavaScriptKeyboardListenersReceiveTerminalInput()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                window.addEventListener('keydown', e => events.push('window:' + e.key), true);
                document.addEventListener('keydown', e => events.push('document:' + e.key), true);
                field.addEventListener('keydown', e => events.push('field:' + e.key + ':' + (e.target === field)));
            }
            export function read() { return events.join(','); }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("window:x,document:x,field:x:true", await module.InvokeAsync<string>("read"));
        Assert.Contains("Typed: x", await Screen(app));
    }

    [Fact]
    public async Task JavaScriptListenersRespectPropagationCancellationAndRemoval()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            function documentCapture(e) { events.push('document-capture'); }
            export function install(field) {
                document.addEventListener('keydown', documentCapture, { capture: 1 });
                document.addEventListener('keydown', documentCapture, true);
                window.addEventListener('keydown', e => events.push('window-capture'), true);
                field.addEventListener('keydown', e => { events.push(e.type + ':' + e.key + ':' + e.ctrlKey + ':' + (e.currentTarget === field)); e.preventDefault(); });
                document.addEventListener('keydown', e => events.push('document-bubble:' + e.defaultPrevented));
                window.addEventListener('keydown', e => events.push('window-bubble'));
            }
            export function remove() { document.removeEventListener('keydown', documentCapture, true); }
            export function read() { let result = events.join(','); events = []; return result; }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("window-capture,document-capture,keydown:x:false:true,document-bubble:true,window-bubble", await module.InvokeAsync<string>("read"));
        Assert.DoesNotContain("Typed: x", await Screen(app));
        await module.InvokeVoidAsync("remove");
        await Key(app, ConsoleKey.Y, 'y');
        Assert.Equal("window-capture,keydown:y:false:true,document-bubble:true,window-bubble", await module.InvokeAsync<string>("read"));
    }

    [Fact]
    public async Task JavaScriptStopPropagationKeepsListenersOnCurrentTarget()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                field.addEventListener('keydown', e => { events.push('first'); e.stopPropagation(); });
                field.addEventListener('keydown', e => events.push('second'));
                document.addEventListener('keydown', e => events.push('document'));
            }
            export function read() { return events.join(','); }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("first,second", await module.InvokeAsync<string>("read"));
    }

    [Fact]
    public async Task WindowStopPropagationStopsDocumentCapture()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                document.addEventListener('keydown', e => events.push('document'), true);
                window.addEventListener('keydown', e => { events.push('window1'); e.stopPropagation(); }, true);
                window.addEventListener('keydown', e => events.push('window2'), true);
                field.addEventListener('keydown', e => events.push('field'));
            }
            export function read() { return events.join(','); }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("window1,window2", await module.InvokeAsync<string>("read"));
    }

    [Fact]
    public async Task DocumentStopPropagationKeepsDocumentListenersButStopsWindow()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                window.addEventListener('keydown', e => events.push('window-capture'), true);
                document.addEventListener('keydown', e => events.push('document-capture'), true);
                field.addEventListener('keydown', e => events.push('field'));
                document.addEventListener('keydown', e => { events.push('document1'); e.stopPropagation(); });
                document.addEventListener('keydown', e => events.push('document2'));
                window.addEventListener('keydown', e => events.push('window-bubble'));
            }
            export function read() { return events.join(','); }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("window-capture,document-capture,field,document1,document2", await module.InvokeAsync<string>("read"));
    }

    [Fact]
    public async Task KeyUpFollowsDefaultActionAndTargetsNewFocus()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                document.addEventListener('keydown', e => events.push('down:' + e.key + ':' + (e.target === field)));
                document.addEventListener('keyup', e => events.push('up:' + e.key + ':' + (e.target === field)));
            }
            export function read() { const result = events.join(','); events = []; return result; }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal("down:x:true,up:x:true", await module.InvokeAsync<string>("read"));
        await Key(app, ConsoleKey.Tab, '\t');
        Assert.Equal("down:Tab:true,up:Tab:false", await module.InvokeAsync<string>("read"));
    }

    [Fact]
    public async Task JavaScriptListenersObserveFocusTransitions()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let events = [];
            export function install(field) {
                for (const type of ['focus', 'blur', 'focusin', 'focusout']) {
                    field.addEventListener(type, e => events.push('field:' + e.type));
                    document.addEventListener(type, e => events.push('document:' + e.type), true);
                    window.addEventListener(type, e => events.push('window:' + e.type), true);
                }
            }
            export function read() { const result = events.join(','); events = []; return result; }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        var focused = await module.InvokeAsync<string>("read");
        Assert.Contains("field:focus", focused);
        Assert.Contains("window:focus", focused);
        Assert.Contains("document:focus", focused);
        Assert.Contains("field:focusin", focused);
        await Key(app, ConsoleKey.Tab, '\t');
        var blurred = await module.InvokeAsync<string>("read");
        Assert.Contains("field:blur", blurred);
        Assert.Contains("window:blur", blurred);
        Assert.Contains("document:blur", blurred);
        Assert.Contains("field:focusout", blurred);
    }

    [Fact]
    public async Task OnceListenerRunsOnlyOnceAndCanRegisterAgain()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let count = 0;
            function handler() { count++; }
            export function install(field) { field.addEventListener('keydown', handler, { once: true }); }
            export function read() { return count; }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        await Key(app, ConsoleKey.Y, 'y');
        Assert.Equal(1, await module.InvokeAsync<int>("read"));
        await module.InvokeVoidAsync("install", field);
        await Key(app, ConsoleKey.Z, 'z');
        Assert.Equal(2, await module.InvokeAsync<int>("read"));
    }

    [Fact]
    public async Task PassiveListenerCannotCancelKeyboardDefault()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let prevented;
            export function install(field) {
                field.addEventListener('keydown', e => { e.preventDefault(); prevented = e.defaultPrevented; }, { passive: 1 });
            }
            export function read() { return prevented; }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.False(await module.InvokeAsync<bool>("read"));
        Assert.Contains("Typed: x", await Screen(app));
    }

    [Fact]
    public async Task ThrowingListenerIsLoggedAndLaterListenersContinue()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let calls = 0;
            export function install(field) {
                field.addEventListener('keydown', () => { throw new Error('listener failed'); });
                field.addEventListener('keydown', () => calls++);
            }
            export function read() { return calls; }
            """;
        var logs = new ListenerTestLoggerProvider();
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => { services.AddTesseraJavaScriptModule("./events.js", script); services.AddLogging(b => b.AddProvider(logs)); }, parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal(1, await module.InvokeAsync<int>("read"));
        Assert.Contains("Typed: x", await Screen(app));
        Assert.Contains(logs.Errors, error => error.Contains("listener failed"));
    }

    [Fact]
    public async Task ListenerStatementLimitIsLoggedAndLaterListenersContinue()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let calls = 0;
            export function install(field) {
                field.addEventListener('keydown', () => { while (true) {} });
                field.addEventListener('keydown', () => calls++);
            }
            export function read() { return calls; }
            """;
        var logs = new ListenerTestLoggerProvider();
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => { services.AddTesseraJavaScriptModule("./events.js", script); services.AddLogging(b => b.AddProvider(logs)); }, parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
        await module.InvokeVoidAsync("install", field);
        await field.FocusAsync();
        await Key(app, ConsoleKey.X, 'x');
        Assert.Equal(1, await module.InvokeAsync<int>("read"));
        Assert.Contains("Typed: x", await Screen(app));
        Assert.NotEmpty(logs.Errors);
    }

    [Fact]
    public async Task ListenerRemovalAndDisposalDoNotAffectAnotherSession()
    {
        const string script = """
            let calls = 0;
            function handler() { calls++; }
            export function install(field) { field.addEventListener('keydown', handler); }
            export function remove(field) { field.removeEventListener('keydown', handler); }
            export function read() { return calls; }
            """;
        async Task<(TesseraBlazorSession App, IJSObjectReference Module, ElementReference Field)> Open()
        {
            var mounted = new TaskCompletionSource<(IJSRuntime, ElementReference)>();
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
            });
            var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
                services => services.AddTesseraJavaScriptModule("./events.js", script), parameters);
            var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var module = await js.InvokeAsync<IJSObjectReference>("import", "./events.js");
            await module.InvokeVoidAsync("install", field);
            await field.FocusAsync();
            return (app, module, field);
        }
        var first = await Open();
        var second = await Open();
        try
        {
            await Key(first.App, ConsoleKey.X, 'x');
            Assert.Equal(1, await first.Module.InvokeAsync<int>("read"));
            Assert.Equal(0, await second.Module.InvokeAsync<int>("read"));
            await first.Module.InvokeVoidAsync("remove", first.Field);
            await Key(first.App, ConsoleKey.Y, 'y');
            Assert.Equal(1, await first.Module.InvokeAsync<int>("read"));
            await first.App.DisposeAsync();
            await Assert.ThrowsAsync<ObjectDisposedException>(async () => await first.Module.InvokeAsync<int>("read"));
            await Key(second.App, ConsoleKey.Z, 'z');
            Assert.Equal(1, await second.Module.InvokeAsync<int>("read"));
        }
        finally
        {
            await first.Module.DisposeAsync();
            await second.Module.DisposeAsync();
            await second.App.DisposeAsync();
        }
    }

    [Fact]
    public async Task JavaScriptCanOpenAndCloseTheSessionDialog()
    {
        var mounted = new TaskCompletionSource<IJSRuntime>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, _) => mounted.SetResult(js))
        });
        const string script = """
            export function open() { document.querySelector("dialog").showModal(); }
            export function close(value) {
                const dialog = document.querySelector("dialog");
                dialog.close(value);
                return dialog.returnValue;
            }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(48, 12,
            services => services.AddTesseraJavaScriptModule("./dialog.js", script), parameters);
        var js = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./dialog.js");
        await module.InvokeVoidAsync("open");
        Assert.Contains("Review changes", await Screen(app));
        Assert.Equal("saved", await module.InvokeAsync<string>("close", "saved"));
        Assert.DoesNotContain("Review changes", await Screen(app));
        await module.InvokeVoidAsync("open");
        Assert.True(await Key(app, ConsoleKey.Escape));
        Assert.DoesNotContain("Review changes", await Screen(app));
    }

    [Fact]
    public async Task PendingPromisesAllowOtherCallsAndErrorsReturnToTheCaller()
    {
        var mounted = new TaskCompletionSource<(IJSRuntime Runtime, ElementReference Field)>();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Ready"] = (Action<IJSRuntime, ElementReference>)((js, field) => mounted.SetResult((js, field)))
        });
        const string script = """
            let resolve;
            export function wait() { return new Promise(done => resolve = done); }
            export function finish() { resolve(42); }
            export function fail() { return Promise.reject(new Error("failed deliberately")); }
            """;
        await using var app = await TesseraBlazorSession.OpenAsync<JavaScriptFixture>(64, 20,
            services => services.AddTesseraJavaScriptModule("./wait.js", script), parameters);
        var (js, field) = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./wait.js");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pending = module.InvokeAsync<int>("wait", timeout.Token).AsTask();
        Assert.False(pending.IsCompleted);
        await module.InvokeVoidAsync("finish");
        Assert.Equal(42, await pending);
        using var cancel = new CancellationTokenSource();
        var canceled = module.InvokeAsync<int>("wait", cancel.Token).AsTask();
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled);
        var failure = await Assert.ThrowsAsync<JSException>(() => module.InvokeVoidAsync("fail").AsTask());
        Assert.Contains("failed deliberately", failure.Message);
        await Assert.ThrowsAsync<JSException>(() => js.InvokeAsync<IJSObjectReference>("import", "./absent.js").AsTask());

        await field.FocusAsync();
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        await Assert.ThrowsAsync<JSException>(() => field.FocusAsync().AsTask());
        await module.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => module.InvokeVoidAsync("finish").AsTask());
    }

    private static async Task ExpectScreen(TesseraBlazorSession app, string expected)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!(await Screen(app)).Contains(expected)) await Task.Delay(10, timeout.Token);
    }

    [Fact]
    public async Task FrameworkFormComponentsCommitValuesAndSubmitThroughEditContext()
    {
        await using var app = await TesseraBlazorSession.OpenAsync<EditFormFixture>(48, 12);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.A, 'A');
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Spacebar, ' ');
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("A is done", await Screen(app));
    }

    [Fact]
    public async Task AsyncInitializationCanWaitForUserInput()
    {
        await using var app = await TesseraBlazorSession.OpenAsync<InitializationFixture>(40, 10)
            .WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Contains("Starting", await Screen(app));
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("Initialized", await Screen(app));
    }

    [Fact]
    public async Task BlankTaskShowsValidationAndDoesNotAddTask()
    {
        await using var app = await OpenTasks();
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Spacebar, ' ');
        await Key(app, ConsoleKey.Enter, '\r');
        var screen = await Screen(app);
        Assert.Contains("Enter a task title", screen);
        Assert.Contains("0 of 1 complete", screen);
    }

    [Fact]
    public async Task RemovingTaskUpdatesCount()
    {
        await using var app = await OpenTasks();
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        var screen = await Screen(app);
        Assert.DoesNotContain("Try the checkbox", screen);
        Assert.Contains("0 of 0 complete", screen);
    }

    [Fact]
    public async Task EnterSubmitsBoundDraftAndSpaceTogglesNewCheckbox()
    {
        await using var app = await OpenTasks();
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.A, 'a');
        await Key(app, ConsoleKey.B, 'b');
        await Key(app, ConsoleKey.Enter, '\r');
        var added = await Screen(app);
        Assert.Contains("0 of 2 complete", added);
        Assert.Contains("ab", added);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Spacebar, ' ');
        Assert.Contains("1 of 2 complete", await Screen(app));
    }

    [Fact]
    public async Task ViewsShareCompletionCountsAndSessionState()
    {
        await using var app = await OpenTasks();
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Spacebar, ' ');
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("1 of 1 complete", await Screen(app));
        Assert.Contains("Back to tasks", await Screen(app));
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("1 of 1 complete", await Screen(app));
        await using var second = await OpenTasks();
        Assert.Contains("0 of 1 complete", await Screen(second));
    }

    [Fact]
    public async Task PendingCallbackAllowsEditsAndKeyedReorderPreservesFocusedInput()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool disposed = false;
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Gate"] = gate, ["OnDisposed"] = (Action)(() => disposed = true)
        });
        await using (var app = await TesseraBlazorSession.OpenAsync<InteractionFixture>(64, 24, parameters: parameters))
        {
            await Key(app, ConsoleKey.Tab);
            await Key(app, ConsoleKey.Enter, '\r');
            Assert.Contains("Waiting", await Screen(app));
            await Key(app, ConsoleKey.Tab);
            await Key(app, ConsoleKey.X, 'x');
            await Key(app, ConsoleKey.F2);
            await app.ResizeAsync(52, 24);
            await Key(app, ConsoleKey.Y, 'y');
            var moved = await Screen(app);
            Assert.Contains("xy /", moved);
            Assert.Contains("Moved", moved);
            Assert.True(moved.IndexOf("Second", StringComparison.Ordinal) < moved.IndexOf("First", StringComparison.Ordinal));
            gate.SetResult();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (!(await Screen(app)).Contains("Finished")) await Task.Delay(10, timeout.Token);
        }
        Assert.True(disposed);
    }
}

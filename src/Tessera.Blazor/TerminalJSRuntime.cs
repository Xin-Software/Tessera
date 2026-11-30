using System.Runtime.CompilerServices;
using System.Text.Json;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Jint;
using Jint.Native;
using Jint.Runtime.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;

namespace Tessera.Blazor;

internal sealed class TerminalJSRuntime(Dispatcher dispatcher, TerminalDom dom,
    IEnumerable<TesseraJavaScript.AppModule> modules, ILogger<TerminalJSRuntime> logger) : IJSRuntime, IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ConditionalWeakTable<IElement, JsValue> _elements = new();
    private Engine? _engine;
    private TerminalEventListeners? _listeners;
    private bool _disposed;

    private Engine CreateEngine()
    {
        var engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromSeconds(3)).MaxStatements(200_000));
        try
        {
            _listeners = new TerminalEventListeners(engine, dom.Document, el => Wrap(engine, el), logger);
            engine.SetValue("document", new DocumentView(dom.Document, el => Wrap(engine, el), _listeners));
            engine.SetValue("__windowEvents", _listeners.Window);
            engine.Execute("globalThis.addEventListener = (...args) => __windowEvents.addEventListener(...args); globalThis.removeEventListener = (...args) => __windowEvents.removeEventListener(...args);");
            engine.SetValue("window", engine.Global);
            var createBlazor = engine.Evaluate("focus => ({ _internal: { domWrapper: { focus } } })");
            Action<TerminalElement, bool> focus = (el, preventScroll) => el.Focus(preventScroll);
            engine.SetValue("Blazor", engine.Invoke(createBlazor, focus));
            foreach (var module in modules) engine.Modules.Add(module.Specifier, module.Source);
            return engine;
        }
        catch { engine.Dispose(); throw; }
    }

    public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
        InvokeAsync<T>(identifier, CancellationToken.None, args);

    public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken token, object?[]? args) =>
        InvokeAsync<T>(null, identifier, token, args);

    private ValueTask<T> InvokeAsync<T>(Reference? reference, string identifier, CancellationToken token, object?[]? args) =>
        new(dispatcher.InvokeAsync(async () =>
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            token.ThrowIfCancellationRequested();
            try
            {
                var engine = _engine ??= CreateEngine();
                JsValue result;
                if (reference is null && identifier == "import")
                {
                    if (args is not [string specifier]) throw new JSException("import expects one module specifier.");
                    result = engine.Modules.StartImport(specifier).Promise;
                }
                else
                {
                    JsValue owner = reference?.Get(this) ?? engine.Global;
                    var path = identifier.Split('.');
                    foreach (var part in path.AsSpan(0, path.Length - 1))
                        owner = engine.GetValue(owner, part);
                    var function = engine.GetValue(owner, path[^1]);
                    if (!function.IsCallable()) throw new JSException($"JavaScript function '{identifier}' was not found.");
                    result = engine.Invoke(function, owner, (args ?? []).Select(MarshalArgument).ToArray());
                }
                if (result.IsPromise()) result = await AwaitPromise(engine, result, token);
                else engine.Advanced.ProcessTasks();
                token.ThrowIfCancellationRequested();
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (typeof(T) == typeof(IJSVoidResult)) return default!;
                if (typeof(T) == typeof(IJSObjectReference))
                    return result.IsObject() ? (T)(object)new Reference(this, result)
                        : throw new JSException($"'{identifier}' did not return a JavaScript object.");
                if (result.IsUndefined() || result.IsNull()) return default!;
                var json = engine.Call(engine.GetValue(engine.GetValue("JSON"), "stringify"), result).AsString();
                return JsonSerializer.Deserialize<T>(json, Json)!;
            }
            catch (Exception ex) when (ex is not (JSException or OperationCanceledException or ObjectDisposedException or OutOfMemoryException))
            {
                throw new JSException($"{identifier}: {ex.Message}", ex);
            }
        }));

    private JsValue MarshalArgument(object? value)
    {
        var engine = _engine!;
        return value switch
        {
            ElementReference element => Wrap(engine, dom.Resolve(element)),
            Reference reference => reference.Get(this),
            IJSObjectReference => throw new JSException("This JavaScript object belongs to another runtime."),
            _ when value?.GetType().IsGenericType == true &&
                value.GetType().GetGenericTypeDefinition() == typeof(DotNetObjectReference<>) =>
                throw new JSException("This host does not support JavaScript callbacks into DotNetObjectReference."),
            _ => engine.Call(engine.GetValue(engine.GetValue("JSON"), "parse"), JsonSerializer.Serialize(value, Json))
        };
    }

    private JsValue Wrap(Engine engine, IElement? element) => element is null ? JsValue.Null :
        _elements.GetValue(element, key => JsValue.FromObject(engine, key switch
        {
            IHtmlInputElement input => new TerminalInputElement(dom, input, _listeners!),
            IHtmlDialogElement dialog => new TerminalDialogElement(dom, dialog, _listeners!),
            _ => new TerminalElement(dom, key, _listeners!)
        }));

    private sealed class DocumentView(IDocument document, Func<IElement?, JsValue> wrap, TerminalEventListeners listeners)
    {
        public void AddEventListener(string type, JsValue callback) => listeners.Add(document, type, callback, JsValue.Undefined);
        public void AddEventListener(string type, JsValue callback, JsValue options) => listeners.Add(document, type, callback, options);
        public void RemoveEventListener(string type, JsValue callback) => listeners.Remove(document, type, callback, JsValue.Undefined);
        public void RemoveEventListener(string type, JsValue callback, JsValue options) => listeners.Remove(document, type, callback, options);
        public JsValue GetElementById(string id) => wrap(document.GetElementById(id));
        public JsValue QuerySelector(string selector) => wrap(document.QuerySelector(selector));
        public JsValue ActiveElement => wrap(document.ActiveElement);
    }

    // Settle on Jint's job queue. Waiting releases the renderer dispatcher, so
    // a later terminal event can invoke JS and resolve the outstanding promise.
    private async Task<JsValue> AwaitPromise(Engine engine, JsValue promise, CancellationToken token)
    {
        var completion = new TaskCompletionSource<JsValue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var resolve = new ClrFunction(engine, "resolve", (_, args) =>
        {
            completion.TrySetResult(args[0]);
            return JsValue.Undefined;
        });
        var reject = new ClrFunction(engine, "reject", (_, args) =>
        {
            completion.TrySetException(new JSException(args[0].ToString()));
            return JsValue.Undefined;
        });
        engine.Invoke(engine.GetValue(promise, "then"), promise, [resolve, reject]);
        engine.Advanced.ProcessTasks();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        using var registration = linked.Token.Register(() => completion.TrySetCanceled(linked.Token));
        return await completion.Task;
    }

    public void Dispose()
    {
        _disposed = true;
        _lifetime.Cancel();
        _lifetime.Dispose();
        _listeners?.Dispose();
        _engine?.Dispose();
        _engine = null;
    }

    private sealed class Reference(TerminalJSRuntime runtime, JsValue value) : IJSObjectReference
    {
        private JsValue? _target = value;
        internal JsValue Get(TerminalJSRuntime owner)
        {
            if (owner != runtime) throw new JSException("This JavaScript object belongs to another terminal session.");
            return _target ?? throw new ObjectDisposedException(nameof(IJSObjectReference));
        }

        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
            InvokeAsync<T>(identifier, CancellationToken.None, args);
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken token, object?[]? args) =>
            runtime.InvokeAsync<T>(this, identifier, token, args);
        public ValueTask DisposeAsync()
        {
            Interlocked.Exchange(ref _target, null);
            return ValueTask.CompletedTask;
        }
    }
}

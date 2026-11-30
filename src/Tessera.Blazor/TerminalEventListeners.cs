using System.Runtime.CompilerServices;
using AngleSharp.Dom;
using AngleSharp.Dom.Events;
using AngleSharp.Html.Dom.Events;
using Jint;
using Jint.Native;
using Jint.Runtime;
using Microsoft.Extensions.Logging;

namespace Tessera.Blazor;

internal sealed class TerminalEventListeners : IDisposable
{
    private readonly Engine _engine;
    private readonly IDocument _document;
    private readonly Func<IElement?, JsValue> _wrap;
    private readonly ILogger _logger;
    private readonly List<Registration> _registrations = [];
    private readonly ConditionalWeakTable<Event, object> _stoppedAtDocument = new();
    private readonly JsValue _createEvent;
    private readonly Dictionary<string, (DomEventHandler Capture, DomEventHandler Bubble)> _windowHandlers = [];
    public WindowView Window { get; }

    public TerminalEventListeners(Engine engine, IDocument document, Func<IElement?, JsValue> wrap, ILogger logger)
    {
        _engine = engine;
        _document = document;
        _wrap = wrap;
        _logger = logger;
        Window = new(this);
        _createEvent = engine.Evaluate("(type,target,currentTarget,key,ctrlKey,shiftKey,altKey,metaKey,preventDefault,stopPropagation,defaultPrevented) => ({type,target,currentTarget,key,ctrlKey,shiftKey,altKey,metaKey,preventDefault,stopPropagation,get defaultPrevented() { return defaultPrevented(); }})");
    }

    private bool Capture(JsValue options) => options.IsBoolean() ? options.AsBoolean() :
        options.IsObject() && Jint.Runtime.TypeConverter.ToBoolean(_engine.GetValue(options, "capture"));

    public void Add(IEventTarget target, string type, JsValue callback, JsValue options, bool window = false)
    {
        if (!callback.IsCallable()) return;
        var capture = Capture(options);
        if (_registrations.Any(r => r.Target == target && r.Type == type && r.Callback.Equals(callback) && r.Capture == capture && r.Window == window)) return;
        if (target == _document || window) EnsureWindowHandlers(type);
        var once = options.IsObject() && Jint.Runtime.TypeConverter.ToBoolean(_engine.GetValue(options, "once"));
        var passive = options.IsObject() && Jint.Runtime.TypeConverter.ToBoolean(_engine.GetValue(options, "passive"));
        Registration registration = null!;
        DomEventHandler handler = (_, ev) => Invoke(ev, registration);
        registration = new Registration(target, type, callback, capture, window, once, passive, handler);
        _registrations.Add(registration);
        if (!window)
        {
            target.AddEventListener(type, handler, capture);
            if (target == _document && !capture)
            {
                var bubble = _windowHandlers[type].Bubble;
                _document.RemoveEventListener(type, bubble, false);
                _document.AddEventListener(type, bubble, false);
            }
        }
    }

    public void Remove(IEventTarget target, string type, JsValue callback, JsValue options, bool window = false)
    {
        var capture = Capture(options);
        var registration = _registrations.FirstOrDefault(r => r.Target == target && r.Type == type && r.Callback.Equals(callback) && r.Capture == capture && r.Window == window);
        if (registration is null) return;
        Remove(registration);
    }

    private void Remove(Registration registration)
    {
        if (!registration.Window) registration.Target.RemoveEventListener(registration.Type, registration.Handler, registration.Capture);
        _registrations.Remove(registration);
        if (!_registrations.Any(r => r.Type == registration.Type && (r.Window || r.Target == _document)) &&
            _windowHandlers.Remove(registration.Type, out var handlers))
        {
            _document.RemoveEventListener(registration.Type, handlers.Capture, true);
            _document.RemoveEventListener(registration.Type, handlers.Bubble, false);
        }
    }

    private void EnsureWindowHandlers(string type)
    {
        if (_windowHandlers.ContainsKey(type)) return;
        DomEventHandler capture = (_, ev) => InvokeWindow(ev, true);
        DomEventHandler bubble = (_, ev) => InvokeWindow(ev, false);
        _windowHandlers.Add(type, (capture, bubble));
        _document.AddEventListener(type, capture, true);
        _document.AddEventListener(type, bubble, false);
    }

    private void InvokeWindow(Event ev, bool capture)
    {
        if (!capture && _stoppedAtDocument.TryGetValue(ev, out _)) return;
        foreach (var r in _registrations.Where(r => r.Window && r.Type == ev.Type && r.Capture == capture).ToArray())
            if (_registrations.Contains(r)) Invoke(ev, r);
    }

    private void Invoke(Event ev, Registration registration)
    {
        // Registration accepts every event name; this bridge only produces keyboard and focus events.
        if (ev.Type is not ("keydown" or "keyup" or "focus" or "blur" or "focusin" or "focusout")) return;
        if (registration.Once) Remove(registration);
        var target = registration.Target;
        var window = registration.Window;
        JsValue current = window ? _engine.Global : target == _document ? _engine.GetValue("document") : _wrap(target as IElement);
        var keyboard = ev as KeyboardEvent;
        Action prevent = () => { if (!registration.Passive) ev.Cancel(); };
        void Stop()
        {
            if (window) ev.StopImmediately();
            else
            {
                if (target == _document) _stoppedAtDocument.GetValue(ev, _ => new object());
                ev.Stop();
            }
        }
        Action stop = Stop;
        Func<bool> prevented = () => ev.IsDefaultPrevented;
        var obj = _engine.Invoke(_createEvent, ev.Type, _wrap(ev.OriginalTarget as IElement), current,
            keyboard?.Key, keyboard?.IsCtrlPressed ?? false, keyboard?.IsShiftPressed ?? false,
            keyboard?.IsAltPressed ?? false, keyboard?.IsMetaPressed ?? false, prevent, stop, prevented);
        try
        {
            _engine.Invoke(registration.Callback, current, [obj]);
            _engine.Advanced.ProcessTasks();
        }
        catch (Exception ex) when (ex is JavaScriptException or StatementsCountOverflowException or TimeoutException)
        {
            _logger.LogError(ex, "JavaScript event listener for {EventType} failed.", ev.Type);
        }
    }

    public void Dispose()
    {
        foreach (var r in _registrations.Where(r => !r.Window)) r.Target.RemoveEventListener(r.Type, r.Handler, r.Capture);
        foreach (var (type, handlers) in _windowHandlers)
        {
            _document.RemoveEventListener(type, handlers.Capture, true);
            _document.RemoveEventListener(type, handlers.Bubble, false);
        }
        _windowHandlers.Clear();
        _registrations.Clear();
    }

    private sealed record Registration(IEventTarget Target, string Type, JsValue Callback, bool Capture, bool Window, bool Once, bool Passive, DomEventHandler Handler);
    public sealed class WindowView(TerminalEventListeners listeners)
    {
        public void AddEventListener(string type, JsValue callback) => listeners.Add(listeners._document, type, callback, JsValue.Undefined, true);
        public void AddEventListener(string type, JsValue callback, JsValue options) => listeners.Add(listeners._document, type, callback, options, true);
        public void RemoveEventListener(string type, JsValue callback) => listeners.Remove(listeners._document, type, callback, JsValue.Undefined, true);
        public void RemoveEventListener(string type, JsValue callback, JsValue options) => listeners.Remove(listeners._document, type, callback, options, true);
    }
}

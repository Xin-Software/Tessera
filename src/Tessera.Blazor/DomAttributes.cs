using System.Globalization;
using System.Runtime.CompilerServices;
using AngleSharp.Dom;
using AngleSharp.Dom.Events;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Dom.Events;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;

namespace Tessera.Blazor;

internal sealed class DomAttributes(Func<ulong, EventFieldInfo?, EventArgs, Task> dispatch)
{
    private sealed class Listener
    {
        public int Owner;
        public ulong Handler;
        public bool PreventDefault;
        public bool StopPropagation;
    }

    private readonly ConditionalWeakTable<IElement, Dictionary<string, Listener>> _listeners = new();

    public void Set(IElement element, int owner, RenderTreeFrame frame)
    {
        var name = frame.AttributeName;
        if (frame.AttributeEventHandlerId != 0)
        {
            var listener = GetListener(element, name[2..]);
            listener.Owner = owner;
            listener.Handler = frame.AttributeEventHandlerId;
        }
        else
            SetValue(element, name, frame.AttributeValue);
    }

    public void Remove(IElement element, string name)
    {
        if (name.StartsWith("on", StringComparison.Ordinal) && _listeners.TryGetValue(element, out var listeners)
            && listeners.TryGetValue(name[2..], out var listener))
            listener.Handler = 0;
        SetValue(element, name, null);
    }

    private void SetValue(IElement element, string name, object? value)
    {
        const string prevent = "__internal_preventDefault_on";
        const string stop = "__internal_stopPropagation_on";
        bool present = value is not (null or false);
        if (name.StartsWith(prevent, StringComparison.Ordinal))
            GetListener(element, name[prevent.Length..]).PreventDefault = present;
        else if (name.StartsWith(stop, StringComparison.Ordinal))
            GetListener(element, name[stop.Length..]).StopPropagation = present;
        else
        {
            string text = value is true ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            if (present) element.SetAttribute(name, text);
            else element.RemoveAttribute(name);
            if (element is IHtmlInputElement input)
            {
                if (name == "value" && input.Value != text) input.Value = text;
                if (name == "checked" && input.IsChecked != present) input.IsChecked = present;
            }
        }
    }

    private Listener GetListener(IElement element, string name)
    {
        var listeners = _listeners.GetOrCreateValue(element);
        if (listeners.TryGetValue(name, out var existing)) return existing;
        var listener = new Listener();
        listeners.Add(name, listener);
        element.AddEventListener(name, (_, ev) => Handle(element, listener, ev));
        return listener;
    }

    private void Handle(IElement element, Listener listener, Event ev)
    {
        if (listener.PreventDefault) ev.Cancel();
        if (listener.StopPropagation) ev.Stop();
        if (listener.Handler == 0) return;
        object? value = ev.OriginalTarget switch
        {
            IHtmlInputElement { Type: "checkbox" } checkbox => checkbox.IsChecked,
            IHtmlInputElement input => input.Value,
            _ => null
        };
        EventArgs args = ev switch
        {
            KeyboardEvent key => new KeyboardEventArgs
            {
                Key = key.Key ?? "", Type = key.Type, CtrlKey = key.GetModifierState("Control"), AltKey = key.GetModifierState("Alt"),
                ShiftKey = key.GetModifierState("Shift"), MetaKey = key.GetModifierState("Meta"), Repeat = key.IsRepeated
            },
            MouseEvent mouse => new MouseEventArgs { Type = mouse.Type, Button = (long)mouse.Button },
            { Type: "input" or "change" } => new ChangeEventArgs { Value = value },
            { Type: "focus" or "blur" or "focusin" or "focusout" } => new FocusEventArgs { Type = ev.Type },
            _ => EventArgs.Empty
        };
        var field = args is ChangeEventArgs && value is not null && ev.OriginalTarget == element
            ? new EventFieldInfo { ComponentId = listener.Owner, FieldValue = value } : null;
        // Dispatch starts synchronously on the renderer's dispatcher. The renderer
        // observes completion so another key can arrive while a callback awaits I/O.
        _ = dispatch(listener.Handler, field, args);
    }
}

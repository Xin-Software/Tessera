using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Tessera.Html;

namespace Tessera.Blazor;

internal sealed class TerminalDom(HtmlTerminalSession session)
{
    public IDocument Document => session.Document;
    public ElementReferenceContext Context { get; set; } = null!;
    public event Action<IElement?>? FocusMoved;
    public event Action? InputChanged;
    public void ShowModal(IHtmlDialogElement dialog) => session.ShowModal(dialog);
    public void CloseDialog(IHtmlDialogElement dialog, string? value) => session.CloseDialog(dialog, value);
    public void InvalidateInput() => InputChanged?.Invoke();

    // The marker belongs to the node, so keyed moves preserve it and removal
    // automatically makes the capture unreachable from this document.
    public static void Capture(IElement element, string id) => element.SetAttribute($"_bl_{id}", "");

    public IElement Resolve(ElementReference reference)
    {
        if (ReferenceEquals(reference.Context, Context) &&
            reference.Id is { Length: > 0 } id && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
            Document.QuerySelector($"[_bl_{id}]") is { } element) return element;
        throw new JSException("The element reference is outside this terminal document or has been removed.");
    }

    public void Focus(IElement element, bool preventScroll)
    {
        if (element is IHtmlElement target && session.Focus(target))
            FocusMoved?.Invoke(preventScroll ? null : element);
    }
}

// Only this small DOM surface is projected into application scripts.
internal class TerminalElement(TerminalDom dom, IElement element, TerminalEventListeners listeners)
{
    protected TerminalDom Dom => dom;
    public void AddEventListener(string type, Jint.Native.JsValue callback) => listeners.Add(element, type, callback, Jint.Native.JsValue.Undefined);
    public void AddEventListener(string type, Jint.Native.JsValue callback, Jint.Native.JsValue options) => listeners.Add(element, type, callback, options);
    public void RemoveEventListener(string type, Jint.Native.JsValue callback) => listeners.Remove(element, type, callback, Jint.Native.JsValue.Undefined);
    public void RemoveEventListener(string type, Jint.Native.JsValue callback, Jint.Native.JsValue options) => listeners.Remove(element, type, callback, options);
    public string Id => element.Id ?? "";
    public string TextContent { get => element.TextContent; set => element.TextContent = value; }
    public string? GetAttribute(string name) => element.GetAttribute(name);
    public void SetAttribute(string name, string value) => element.SetAttribute(name, value);
    public void RemoveAttribute(string name) => element.RemoveAttribute(name);
    public void Focus() => dom.Focus(element, false);
    protected void InvalidateInput() => dom.InvalidateInput();
    internal void Focus(bool preventScroll) => dom.Focus(element, preventScroll);
}

internal sealed class TerminalInputElement(TerminalDom dom, IHtmlInputElement input, TerminalEventListeners listeners) : TerminalElement(dom, input, listeners)
{
    public string Value
    {
        get => input.Value;
        set { input.Value = value; InvalidateInput(); }
    }

    public bool Checked
    {
        get => input.IsChecked;
        set { input.IsChecked = value; InvalidateInput(); }
    }
}

internal sealed class TerminalDialogElement(TerminalDom dom, IHtmlDialogElement dialog, TerminalEventListeners listeners) : TerminalElement(dom, dialog, listeners)
{
    public bool Open => dialog.Open;
    public string ReturnValue { get => dialog.ReturnValue ?? ""; set => dialog.ReturnValue = value; }
    public void ShowModal() => Dom.ShowModal(dialog);
    public void Close(string? value = null) => Dom.CloseDialog(dialog, value);
}

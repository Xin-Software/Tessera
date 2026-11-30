using System.Globalization;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Dom.Events;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Dom.Events;
using Tessera.Core.Interactivity.Events;

namespace Tessera.Html;

internal sealed class DocumentKeyboard(IDocument document, DefaultRenderDevice device, Action<string> followLink, Action<HtmlFormSubmitEvent> submit)
{
    private IHtmlInputElement? _edited;
    private string? _originalValue;
    private int _focusGeneration;

    private readonly List<ModalDialog> _modals = [];
    public IReadOnlyList<ModalDialog> Modals => _modals;
    private ModalDialog? Top => _modals.LastOrDefault();

    public void ShowModal(IHtmlDialogElement dialog)
    {
        ReconcileFocus();
        if (!document.Contains(dialog)) throw new InvalidOperationException("The dialog must be in this session's document.");
        if (_modals.Any(modal => modal.Element == dialog)) return;
        if (dialog.Open) throw new InvalidOperationException("The dialog is already open nonmodally.");
        _modals.Add(new ModalDialog(dialog, document.ActiveElement as IHtmlElement));
        dialog.Open = true;
        FocusDialog(dialog);
    }

    public void CloseDialog(IHtmlDialogElement dialog, string? value)
    {
        if (dialog.Owner != document) throw new InvalidOperationException("The dialog belongs to another document.");
        if (!dialog.Open) return;
        dialog.Close(value ?? dialog.ReturnValue);
        ReconcileFocus();
        dialog.Dispatch(new Event("close", false, false));
    }

    private void RequestClose(IHtmlDialogElement dialog)
    {
        if (dialog.Dispatch(new Event("cancel", false, true))) CloseDialog(dialog, null);
    }

    private void FocusDialog(IHtmlDialogElement dialog)
    {
        if (dialog.HasAttribute("autofocus") && Focus(dialog)) return;
        foreach (var element in dialog.QuerySelectorAll("[autofocus]").OfType<IHtmlElement>())
            if (Focus(element)) return;
        foreach (var element in dialog.QuerySelectorAll("*").OfType<IHtmlElement>())
            if (TabIndex(element) >= 0 && Focus(element)) return;
        Focus(dialog);
    }

    public bool Focus(IHtmlElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!CanFocus(element, Styles())) return false;
        if (element.IsFocused) return true;
        var generation = ++_focusGeneration;
        // AngleSharp requires tabindex to focus the dialog itself.
        bool needsTabIndex = element is IHtmlDialogElement && !element.HasAttribute("tabindex");
        if (needsTabIndex) element.SetAttribute("tabindex", "-1");
        try
        {
            if (document.ActiveElement is IHtmlElement previous && !ReferenceEquals(previous, element))
            {
                previous.DoBlur();
                previous.Dispatch(new Event("focusout", true, false));
                if (generation != _focusGeneration) return element.IsFocused;
            }
            if (!CanFocus(element, Styles())) return false;
            element.DoFocus();
            if (element.IsFocused) element.Dispatch(new Event("focusin", true, false));
        }
        finally
        {
            if (needsTabIndex && element.GetAttribute("tabindex") == "-1") element.RemoveAttribute("tabindex");
        }
        if (Top is { } modal && element.IsFocused) modal.Reveal = element;
        return element.IsFocused;
    }

    public void ReconcileFocus()
    {
        IHtmlElement? restore = null;
        for (int i = _modals.Count - 1; i >= 0; i--)
        {
            var modal = _modals[i];
            if (modal.Element.Open && document.Contains(modal.Element)) continue;
            bool wasTop = i == _modals.Count - 1;
            _modals.RemoveAt(i);
            foreach (var remaining in _modals)
                if (remaining.Opener is { } opener && modal.Element.Contains(opener)) remaining.Opener = modal.Opener;
            if (wasTop) restore = modal.Opener;
        }
        if (restore is not null) Focus(restore);
        if (document.ActiveElement is IHtmlElement active && !CanFocus(active, Styles()))
        {
            active.DoBlur();
            active.Dispatch(new Event("focusout", true, false));
        }
        if (Top is { } top && (document.ActiveElement is not { } focused || !top.Element.Contains(focused)))
            FocusDialog(top.Element);
        if (_edited is not null && !document.Contains(_edited))
            _edited = null;
    }

    public bool Handle(KeyPressEvent key)
    {
        try
        {
            return HandleCore(key);
        }
        finally
        {
            var target = document.ActiveElement ?? document.Body ?? document.DocumentElement;
            target?.Dispatch(CreateKeyboardEvent("keyup", key));
        }
    }

    private bool HandleCore(KeyPressEvent key)
    {
        ReconcileFocus();
        var modal = Top;
        bool handled = HandleDocumentKey(key, modal);
        if (handled || modal is null) return handled;
        if (modal != Top) return true;
        int step = Math.Max(1, modal.VisibleRows - 1);
        switch (key.Key)
        {
            case ConsoleKey.PageDown: modal.ScrollTop += step; break;
            case ConsoleKey.PageUp: modal.ScrollTop -= step; break;
            case ConsoleKey.DownArrow: modal.ScrollTop++; break;
            case ConsoleKey.UpArrow: modal.ScrollTop--; break;
            case ConsoleKey.Home: modal.ScrollTop = 0; break;
            case ConsoleKey.End: modal.ScrollTop = int.MaxValue; break;
            default: return false;
        }
        modal.ScrollTop = Math.Clamp(modal.ScrollTop, 0, modal.MaxScroll);
        modal.Reveal = null;
        return true;
    }

    private bool HandleDocumentKey(KeyPressEvent key, ModalDialog? modal)
    {
        var target = document.ActiveElement ?? document.Body ?? document.DocumentElement;
        if (target is null) return false;
        var modifiers = key.Modifiers;
        if (!target.Dispatch(CreateKeyboardEvent("keydown", key))) return true;
        if ((modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt)) != 0) return false;
        if (key.Key == ConsoleKey.Escape && modal is not null)
        {
            if (Top == modal && !string.Equals(modal.Element.GetAttribute("closedby"), "none", StringComparison.OrdinalIgnoreCase))
                RequestClose(modal.Element);
            return true;
        }
        if (key.Key == ConsoleKey.Tab)
            return MoveFocus(modifiers.HasFlag(ConsoleModifiers.Shift));
        if (!ReferenceEquals(target, document.ActiveElement) || target is not IHtmlElement active || !CanFocus(active, Styles()))
            return false;

        if (active is IHtmlInputElement input && IsTextField(input))
            return HandleText(input, key);
        bool button = active is IHtmlButtonElement || active is IHtmlInputElement { Type: "button" or "submit" or "reset" };
        bool checkbox = active is IHtmlInputElement { Type: "checkbox" };
        bool link = active is IHtmlAnchorElement && active.HasAttribute("href");
        if ((key.Key == ConsoleKey.Enter && (button || link)) || (key.Key == ConsoleKey.Spacebar && (button || checkbox)))
        {
            Activate(active);
            return true;
        }
        return false;
    }

    private KeyboardEvent CreateKeyboardEvent(string type, KeyPressEvent key)
    {
        var modifiers = key.Modifiers;
        var names = new List<string>(3);
        if (modifiers.HasFlag(ConsoleModifiers.Shift)) names.Add("Shift");
        if (modifiers.HasFlag(ConsoleModifiers.Control)) names.Add("Control");
        if (modifiers.HasFlag(ConsoleModifiers.Alt)) names.Add("Alt");
        var keyName = key.Key switch
        {
            ConsoleKey.LeftArrow => "ArrowLeft",
            ConsoleKey.RightArrow => "ArrowRight",
            ConsoleKey.UpArrow => "ArrowUp",
            ConsoleKey.DownArrow => "ArrowDown",
            _ => char.IsControl(key.Char) ? key.Key.ToString() : key.Char.ToString()
        };
        return new KeyboardEvent(type, true, true, document.DefaultView, 0,
            keyName, KeyboardLocation.Standard, string.Join(' ', names), false);
    }

    private void Activate(IHtmlElement element)
    {
        var checkbox = element as IHtmlInputElement;
        bool toggle = checkbox?.Type == "checkbox";
        bool previous = toggle && checkbox!.IsChecked;
        if (toggle) checkbox!.IsChecked = !previous;
        var click = new MouseEvent("click", true, true, document.DefaultView, 0,
            0, 0, 0, 0, false, false, false, false, MouseButton.Primary, null);
        var accepted = element.Dispatch(click);
        if (accepted && element is IHtmlAnchorElement link && link.HasAttribute("href"))
            followLink(link.Href);
        if (accepted && element is IHtmlButtonElement && element.GetAttribute("commandfor") is { } id &&
            document.GetElementById(id) is IHtmlDialogElement dialog)
        {
            switch (element.GetAttribute("command")?.ToLowerInvariant())
            {
                case "show-modal": if (!dialog.Open) ShowModal(dialog); return;
                case "request-close": if (dialog.Open) RequestClose(dialog); return;
                case "close": CloseDialog(dialog, null); return;
            }
        }
        if (accepted && SubmitButtonForm(element) is { } form) Submit(form, element);
        if (!toggle) return;
        if (!accepted)
        {
            checkbox!.IsChecked = previous;
            return;
        }
        Notify(element, "input");
        Notify(element, "change");
    }

    private static IHtmlFormElement? SubmitButtonForm(IHtmlElement element) => element switch
    {
        IHtmlButtonElement { Type: "submit" } button => button.Form,
        IHtmlInputElement { Type: "submit" } input => input.Form,
        _ => null
    };

    private void ImplicitSubmit(IHtmlFormElement form)
    {
        var button = form.Elements.OfType<IHtmlElement>().FirstOrDefault(e => SubmitButtonForm(e) == form);
        if (button is not null)
        {
            if (!button.Matches(":disabled")) Activate(button);
        }
        else if (form.Elements.OfType<IHtmlInputElement>().Count(e =>
            IsTextField(e) || e.Type is "email" or "date" or "month" or "week" or "time" or "datetime-local" or "number") <= 1)
        {
            Submit(form, null);
        }
    }

    private void Submit(IHtmlFormElement form, IHtmlElement? submitter)
    {
        if (!form.NoValidate && submitter?.HasAttribute("formnovalidate") != true)
        {
            foreach (var field in form.Elements.OfType<IValidation>())
            {
                if (!field.WillValidate || field.CheckValidity()) continue;
                if (field is IHtmlElement invalid) Focus(invalid);
                return;
            }
        }
        var ev = new HtmlFormSubmitEvent(form, submitter);
        if (!form.Dispatch(ev)) return;
        if (ev.Method == "dialog")
        {
            if (form.Closest("dialog") is IHtmlDialogElement dialog)
                CloseDialog(dialog, submitter?.GetAttribute("value"));
            return;
        }
        submit(ev);
    }

    private bool MoveFocus(bool backwards)
    {
        var elements = document.All.OfType<IHtmlElement>().ToArray();
        var styles = Styles();
        var ordered = elements.Where(e => TabIndex(e) >= 0 && CanFocus(e, styles))
            .OrderBy(e => TabIndex(e) == 0 ? (long)int.MaxValue + 1 : TabIndex(e)).ToArray();
        if (ordered.Length == 0) return Top is not null;
        int current = Array.IndexOf(ordered, document.ActiveElement);
        if (current < 0 && document.ActiveElement is IHtmlElement anchor)
        {
            // A programmatically focused tabindex=-1 element is a starting point in DOM order.
            var following = backwards ? elements.Reverse() : elements.AsEnumerable();
            var next = following.SkipWhile(e => e != anchor).Skip(1).FirstOrDefault(e => ordered.Contains(e));
            if (next is not null) return Focus(next);
        }
        int index = current < 0 ? (backwards ? ordered.Length - 1 : 0)
            : (current + (backwards ? -1 : 1) + ordered.Length) % ordered.Length;
        return Focus(ordered[index]);
    }

    private static int TabIndex(IHtmlElement element) =>
        int.TryParse(element.GetAttribute("tabindex"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
            ? index : IsNativeControl(element) ? 0 : -1;

    private static bool IsNativeControl(IHtmlElement e) =>
        e is IHtmlButtonElement or IHtmlInputElement or IHtmlTextAreaElement or IHtmlSelectElement ||
        e is IHtmlAnchorElement && e.HasAttribute("href");

    private IStyleCollection Styles() => ViewportStyles.For(document, device);

    private bool CanFocus(IHtmlElement element, IStyleCollection styles)
    {
        if (element.Owner != document || !document.Contains(element) || element is IHtmlInputElement { Type: "hidden" } ||
            element.Matches(":disabled") || element.Closest("[hidden]") is not null)
            return false;
        if (Top is { } top && !top.Element.Contains(element)) return false;
        if (element.Closest("[inert]") is { } inert && (Top is null || Top.Element.Contains(inert))) return false;
        if (element is not IHtmlDialogElement && !IsNativeControl(element) && !int.TryParse(element.GetAttribute("tabindex"), out _))
            return false;
        if (styles.GetDeclarations(element).GetPropertyValue("visibility") is "hidden" or "collapse") return false;
        for (IElement? e = element; e is not null; e = e.ParentElement)
            if (styles.GetDeclarations(e).GetPropertyValue("display") == "none") return false;
        return true;
    }

    internal static bool IsTextField(IHtmlInputElement input) =>
        input.Type is "text" or "search" or "tel" or "url" or "password";

    private bool HandleText(IHtmlInputElement input, KeyPressEvent key)
    {
        if (key.Key == ConsoleKey.Enter)
        {
            Commit(input);
            if (input.Form is { } form) ImplicitSubmit(form);
            return true;
        }
        var value = input.Value;
        int start = Math.Clamp(input.SelectionStart, 0, value.Length);
        int end = Math.Clamp(input.SelectionEnd, start, value.Length);
        int previous = Math.Max(0, start - (start >= 2 && char.IsSurrogatePair(value, start - 2) ? 2 : 1));
        int next = Math.Min(value.Length, end + (end < value.Length && char.IsSurrogatePair(value, end) ? 2 : 1));
        int caret = key.Key switch
        {
            ConsoleKey.Home => 0,
            ConsoleKey.End => value.Length,
            ConsoleKey.LeftArrow => start == end ? previous : start,
            ConsoleKey.RightArrow => start == end ? next : end,
            _ => -1
        };
        if (caret >= 0)
        {
            input.SelectionStart = input.SelectionEnd = caret;
            return true;
        }
        string replacement = "";
        switch (key.Key)
        {
            case ConsoleKey.Backspace:
                if (start == end) start = previous;
                break;
            case ConsoleKey.Delete:
                if (start == end) end = next;
                break;
            default:
                if (char.IsControl(key.Char)) return false;
                replacement = key.Char.ToString();
                if (input.MaxLength >= 0 && value.Length - (end - start) + replacement.Length > input.MaxLength)
                    return true;
                break;
        }
        if (input.IsReadOnly) return true;
        var updated = value[..start] + replacement + value[end..];
        if (updated == value && start == end) return true;
        if (_edited != input)
        {
            _edited = input;
            _originalValue = value;
        }
        input.Value = updated;
        input.SelectionStart = input.SelectionEnd = start + replacement.Length;
        Notify(input, "input");
        return true;
    }

    public void Commit(IHtmlInputElement input)
    {
        if (_edited != input) return;
        _edited = null;
        if (input.Value != _originalValue) Notify(input, "change");
    }

    private static void Notify(IElement element, string name) => element.Dispatch(new Event(name, true, false));
}

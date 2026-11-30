using AngleSharp;
using AngleSharp.Css;
using AngleSharp.Dom;
using AngleSharp.Dom.Events;
using AngleSharp.Html.Dom;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;

namespace Tessera.Html;

/// <summary>A live terminal document. Serialize DOM access, input and painting on the host's event loop.</summary>
public sealed class HtmlTerminalSession : IDisposable
{
    internal const int CellWidth = 8;
    internal const int CellHeight = 16;
    private readonly HtmlTerminalRenderer _renderer;
    private readonly IBrowsingContext _context;
    private readonly DefaultRenderDevice _device;
    private readonly MutationObserver _observer;
    private readonly DocumentImages _images;
    private readonly ColorAnimations _animations;
    private readonly DocumentKeyboard _keyboard;
    private ElementStyleCache? _elementStyles;
    private bool _hasRendered;
    private bool _disposed;

    internal HtmlTerminalSession(HtmlTerminalRenderer renderer, IBrowsingContext context, IDocument document, DefaultRenderDevice device, DocumentImages images)
    {
        (_renderer, _context, Document, _device) = (renderer, context, document, device);
        _animations = new ColorAnimations(renderer.AnimationClock);
        _images = images;
        _keyboard = new DocumentKeyboard(document, device, href => LinkActivated?.Invoke(href), ev => FormSubmitted?.Invoke(ev));
        _observer = new MutationObserver((_, _) => Invalidate());
        _observer.Connect(document, childList: true, subtree: true, attributes: true, characterData: true);
        foreach (var name in InteractionEvents)
            document.AddEventListener(name, OnInteraction, true);
        if (document.ActiveElement is null)
        {
            foreach (var element in document.QuerySelectorAll("[autofocus]").OfType<IHtmlElement>())
                if (_keyboard.Focus(element)) break;
        }
    }

    private static readonly string[] InteractionEvents = ["focus", "blur", "input", "change"];

    public IDocument Document { get; }

    /// <summary>Requests a new frame. Mutation notifications can arrive on another thread.</summary>
    public event Action? Invalidated;

    /// <summary>Raised after the default keyboard activation of a link, with its resolved href.</summary>
    public event Action<string>? LinkActivated;

    /// <summary>Raised after a native form submission passes validation and its DOM submit event completes uncanceled.</summary>
    public event Action<HtmlFormSubmitEvent>? FormSubmitted;

    public void Resize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (width == _device.ViewPortWidth / CellWidth && height == _device.ViewPortHeight / CellHeight) return;
        SetViewport(_device, width, height);
        if (_keyboard.Modals.LastOrDefault() is { } modal)
            modal.Reveal = Document.ActiveElement as IHtmlElement;
        Invalidate();
    }

    internal static void SetViewport(DefaultRenderDevice device, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        int pixelsWide = checked(width * CellWidth), pixelsHigh = checked(height * CellHeight);
        device.DeviceWidth = device.ViewPortWidth = pixelsWide;
        device.DeviceHeight = device.ViewPortHeight = pixelsHigh;
    }

    /// <summary>True when the interactive host should paint another animation frame.</summary>
    public bool AnimationFrameDue => _animations.FrameDue;

    public CellBuffer Render(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _keyboard.ReconcileFocus();
        return _renderer.Render(Document, _device, _images, _animations, StyleCacheForFrame(), _keyboard.Modals, null, null, cancellationToken).Frame;
    }

    /// <summary>Paints a vertically scrollable document and returns the actual first visible row. Pass an element to bring its first row into view.</summary>
    public (CellBuffer Frame, int Top) RenderViewport(int top, IElement? reveal = null, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _keyboard.ReconcileFocus();
        return _renderer.Render(Document, _device, _images, _animations, StyleCacheForFrame(), _keyboard.Modals, top, reveal, cancellationToken);
    }

    private ElementStyleCache? StyleCacheForFrame()
    {
        if (!_hasRendered)
        {
            _hasRendered = true;
            return null;
        }

        _elementStyles ??= new();
        _elementStyles.BeginFrame();
        return _elementStyles;
    }

    /// <summary>Reloads the set of image sources after a host changes the live DOM.</summary>
    public async Task RefreshImagesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _images.RefreshAsync(Document, cancellationToken).ConfigureAwait(false);
        Invalidate();
    }

    /// <summary>Opens a connected dialog in the viewport's modal layer and moves focus inside.</summary>
    public void ShowModal(IHtmlDialogElement dialog)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(dialog);
        _keyboard.ShowModal(dialog);
        Invalidate();
    }

    /// <summary>Closes an open dialog and optionally updates its return value.</summary>
    public void CloseDialog(IHtmlDialogElement dialog, string? returnValue = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(dialog);
        _keyboard.CloseDialog(dialog, returnValue);
        Invalidate();
    }

    public bool Focus(IHtmlElement element)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        // A Razor update can remove an open dialog and focus the next view before the next paint.
        if (_keyboard.Modals.Count > 0) _keyboard.ReconcileFocus();
        return _keyboard.Focus(element);
    }

    /// <summary>Dispatches a key and applies its terminal default action. Returns true when consumed.</summary>
    public bool HandleKey(KeyPressEvent key)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var handled = _keyboard.Handle(key);
        if (handled) Invalidate();
        return handled;
    }

    private void OnInteraction(object sender, Event ev)
    {
        if (ev.Type == "blur" && ev.OriginalTarget is IHtmlInputElement input)
            _keyboard.Commit(input);
        Invalidate();
    }

    private void Invalidate()
    {
        if (!_disposed) Invalidated?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _observer.Disconnect();
        foreach (var name in InteractionEvents)
            Document.RemoveEventListener(name, OnInteraction, true);
        Invalidated = null;
        LinkActivated = null;
        FormSubmitted = null;
        _images.Clear();
        _elementStyles = null;
        Document.Dispose();
        _context.Dispose();
    }
}

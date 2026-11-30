using AngleSharp;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Io;
using AngleSharp.Html.Dom;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Tessera.Css.Values;

namespace Tessera.Html;

/// <summary>Opens live HTML terminal sessions and renders one-shot snapshots.</summary>
public sealed class HtmlTerminalRenderer
{
    /// <summary>Monotonic clock used to sample CSS animations in each session.</summary>
    public TimeProvider AnimationClock { get; init; } = TimeProvider.System;

    private readonly HttpClient? _resourceClient;

    public HtmlTerminalRenderer() { }

    /// <summary>Enables HTTP(S) images and stylesheets on web documents using a host-owned client.</summary>
    public HtmlTerminalRenderer(HttpClient imageClient) =>
        _resourceClient = imageClient ?? throw new ArgumentNullException(nameof(imageClient));

    private readonly LayoutEngine _layout = new([new LeafLayoutAlgorithm(), new LinearLayoutAlgorithm(), new GridLayoutAlgorithm(), new SizedBoxAlgorithm(), new InlineFlowAlgorithm(), new TableRowAlgorithm()]);
    private readonly RenderTreeEngine _renderer = new();
    private readonly IPropertyResolver _properties = new PropertyResolver(AmbientPropertyContext.Empty);
    private readonly IUnitConverter _units = new UnitConverter([new PxUnitConversion(), new EmUnitConversion(), new RemUnitConversion()]);

    public async Task<CellBuffer> RenderAsync(string html, int width, int height, CancellationToken cancellationToken = default)
    {
        using var session = await OpenAsync(html, width, height, cancellationToken).ConfigureAwait(false);
        return session.Render(cancellationToken);
    }

    public async Task<CellBuffer> RenderFileAsync(string path, int width, int height, CancellationToken cancellationToken = default)
    {
        using var session = await OpenFileAsync(path, width, height, cancellationToken).ConfigureAwait(false);
        return session.Render(cancellationToken);
    }

    public Task<HtmlTerminalSession> OpenAsync(string html, int width, int height, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(html);
        return OpenDocumentAsync(html, null, width, height, cancellationToken);
    }

    /// <summary>Opens supplied HTML with an absolute document URL for resolving links. Web stylesheets and images use the supplied HTTP client.</summary>
    public Task<HtmlTerminalSession> OpenAsync(string html, Uri documentAddress, int width, int height, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(documentAddress);
        if (!documentAddress.IsAbsoluteUri) throw new ArgumentException("Expected an absolute URL.", nameof(documentAddress));
        return OpenDocumentAsync(html, documentAddress, width, height, cancellationToken);
    }

    /// <summary>Displays a standalone bitmap. The caller retains ownership of the input stream.</summary>
    public Task<HtmlTerminalSession> OpenImageAsync(Stream content, Uri documentAddress, int width, int height, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(documentAddress);
        if (!documentAddress.IsAbsoluteUri) throw new ArgumentException("Expected an absolute URL.", nameof(documentAddress));
        const string html = "<style>body{margin:0}</style><img src='#image' alt='Image'>";
        return OpenDocumentAsync(html, documentAddress, width, height, cancellationToken, imageStream: content);
    }

    public async Task<HtmlTerminalSession> OpenFileAsync(string path, int width, int height, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(path);
        var html = await File.ReadAllTextAsync(fullPath, cancellationToken).ConfigureAwait(false);
        return await OpenDocumentAsync(html, new Uri(fullPath), width, height, cancellationToken, new LocalStylesheetRequester()).ConfigureAwait(false);
    }

    private async Task<HtmlTerminalSession> OpenDocumentAsync(string html, Uri? address, int width, int height, CancellationToken cancellationToken, LocalStylesheetRequester? localCss = null, Stream? imageStream = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var device = new DefaultRenderDevice
        {
            FontSize = 16,
            IsScripting = false
        };
        HtmlTerminalSession.SetViewport(device, width, height);
        var config = Configuration.Default.WithCss().WithRenderDevice(device).WithOnly<IStylingService>(new ViewportStyles());
        if (localCss is not null)
        {
            config = config.With(localCss).WithDefaultLoader(new LoaderOptions
            {
                IsResourceLoadingEnabled = true,
                Filter = request => Uri.TryCreate(request.Address.Href, UriKind.Absolute, out var uri)
                    && uri.IsFile && string.IsNullOrEmpty(uri.Host) && Path.GetExtension(uri.LocalPath).Equals(".css", StringComparison.OrdinalIgnoreCase)
            });
        }
        else if (address?.Scheme is "http" or "https" && _resourceClient is not null)
        {
            config = config.With(new WebStylesheets(_resourceClient, cancellationToken))
                .WithOnly<IResourceLoader>(ctx => new StylesheetLoader(ctx));
        }
        var context = BrowsingContext.New(config);
        IDocument? document = null;
        try
        {
            // A table starts its own text alignment. Checkbox glyphs draw their own outline.
            context.GetService<ICssDefaultStyleSheetProvider>()!.AppendDefault(
                "table {text-align:start} input[type=checkbox i] { display: inline; border: none; background-color: transparent; padding: 0; margin: 0 }" +
                "dialog {display:block; margin:0; padding:8px; border:1px solid #94a3b8; color:#edf2f7; background-color:#263449} dialog:not([open]) {display:none}");
            document = await context.OpenAsync(r =>
            {
                if (address is not null) r.Address(address.AbsoluteUri);
                r.Content(html);
            }, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            var images = new DocumentImages(localCss is not null, address?.Scheme is "http" or "https" ? _resourceClient : null);
            if (imageStream is not null)
                await images.SetDocumentImageAsync((IHtmlImageElement)document.QuerySelector("img")!, imageStream, cancellationToken).ConfigureAwait(false);
            else
                await images.RefreshAsync(document, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return new HtmlTerminalSession(this, context, document, device, images);
        }
        catch
        {
            document?.Dispose();
            context.Dispose();
            throw;
        }
    }

    internal (CellBuffer Frame, int Top) Render(IDocument document, DefaultRenderDevice device, DocumentImages images, ColorAnimations animations, ElementStyleCache? elementStyles, IReadOnlyList<ModalDialog> modals, int? scrollTop, IElement? reveal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var styles = ViewportStyles.For(document, device);
        var tree = RenderTree.Create();
        tree.Root.SetLayoutElement(new BoxElement(), LinearLayout.Simple(Axis.Column));
        animations.BeginFrame(document, device);
        var builder = new HtmlTreeBuilder(tree, styles, cancellationToken, modals.Count == 0 ? reveal : null, images, animations, modals, elementStyles);
        builder.AppendDocument(document.DocumentElement);

        var viewport = Rectangle.New(0, 0, device.ViewPortWidth / HtmlTerminalSession.CellWidth, device.ViewPortHeight / HtmlTerminalSession.CellHeight);
        var layoutContext = _layout.CreateContext(_units, _properties);
        var bounds = viewport;
        int top = 0;
        if (scrollTop.HasValue)
        {
            layoutContext = layoutContext with { AllowVerticalOverflow = true };
            var size = _layout.Measure(layoutContext, tree.Root, new Size(viewport.Width, viewport.Height));
            int height = Math.Max(viewport.Height, size.Height);
            top = Math.Clamp(scrollTop.Value, 0, height - viewport.Height);
            bounds = bounds with { Y = -top, Height = height };
        }
        _layout.ArrangeSubtree(layoutContext, tree.Root, bounds);
        if (reveal is not null && builder.TargetRow() is { } row && (row < 0 || row >= viewport.Height))
        {
            top = Math.Clamp(top + (row < 0 ? row : row - viewport.Height + 1), 0, bounds.Height - viewport.Height);
            _layout.ArrangeSubtree(layoutContext, tree.Root, bounds with { Y = -top });
        }
        builder.ArrangeFixed(new Size(viewport.Width, viewport.Height), layoutContext);
        var frame = _renderer.Render(tree, new RenderContext(viewport, viewport, _units, _properties));
        foreach (var modal in modals)
            PaintModal(modal, frame, styles, images, animations, modals, elementStyles, cancellationToken);
        animations.EndFrame();
        return (frame, top);
    }

    private void PaintModal(ModalDialog modal, CellBuffer frame, IStyleCollection styles, DocumentImages images,
        ColorAnimations animations, IReadOnlyList<ModalDialog> modals, ElementStyleCache? elementStyles, CancellationToken cancellationToken)
    {
        var tree = RenderTree.Create();
        tree.Root.SetLayoutElement(new BoxElement(), LinearLayout.Simple(Axis.Column));
        var builder = new HtmlTreeBuilder(tree, styles, cancellationToken, modal.Reveal, images, animations, modals, elementStyles);
        if (builder.AppendDialog(modal.Element) is not { } dialog) return;
        var layout = _layout.CreateContext(_units, _properties) with { AllowVerticalOverflow = true };
        var size = dialog.Size;
        var limit = size.Resolve(dialog.Node, new Size(frame.Width, frame.Height), layout);
        int preferredWidth = size.Width.IsAuto ? _layout.Measure(layout, dialog.Node, limit).Width : limit.Width;
        int width = Math.Clamp(preferredWidth, 1, frame.Width);
        int contentHeight = _layout.Measure(layout, dialog.Node, new Size(width, frame.Height)).Height;
        int height = Math.Clamp(size.Height.IsAuto ? contentHeight : limit.Height, 1, frame.Height);
        modal.VisibleRows = height;
        modal.MaxScroll = Math.Max(0, contentHeight - height);
        modal.ScrollTop = Math.Clamp(modal.ScrollTop, 0, modal.MaxScroll);
        var bounds = Rectangle.New(0, -modal.ScrollTop, width, Math.Max(contentHeight, height));
        var panel = Rectangle.New(0, 0, width, height);
        tree.Root.Set(new LayoutBoxComponent(panel, panel));
        _layout.ArrangeSubtree(layout, dialog.Node, bounds);
        if (builder.TargetRow() is { } row && (row < 0 || row >= height))
        {
            modal.ScrollTop = Math.Clamp(modal.ScrollTop + (row < 0 ? row : row - height + 1), 0, modal.MaxScroll);
            _layout.ArrangeSubtree(layout, dialog.Node, bounds with { Y = -modal.ScrollTop });
        }
        modal.Reveal = null;
        builder.ArrangeFixed(new Size(width, height), layout);
        var overlay = _renderer.Render(tree, new RenderContext(panel, panel, _units, _properties));
        for (int y = 0; y < frame.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (int x = 0; x < frame.Width; x++)
            {
                var cell = frame[x, y];
                frame[x, y] = cell with
                {
                    Foreground = Dim(cell.Foreground ?? new RgbaColor(220, 220, 220)),
                    Background = Dim(cell.Background ?? new RgbaColor(0, 0, 0))
                };
            }
        }
        frame.Blit(overlay, (frame.Width - width) / 2, (frame.Height - height) / 2);
    }

    private static RgbaColor Dim(RgbaColor color) =>
        new((byte)(color.R / 2), (byte)(color.G / 2), (byte)(color.B / 2));
}

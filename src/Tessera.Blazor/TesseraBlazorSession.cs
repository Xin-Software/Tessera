using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Html;

namespace Tessera.Blazor;

/// <summary>Hosts a live component tree, its services and its document for one terminal.</summary>
public sealed class TesseraBlazorSession : IAsyncDisposable
{
    private readonly HtmlTerminalSession _html;
    private readonly ServiceProvider _provider;
    private readonly ComponentDomRenderer _renderer;
    private readonly TerminalNavigation _navigation;
    private int _focusVersion;
    private int _top;
    private int _height;
    private int _dirty = 1;
    private IElement? _reveal;

    private TesseraBlazorSession(HtmlTerminalSession html, ServiceProvider provider, TerminalNavigation navigation, int height)
    {
        (_html, _provider, _navigation, _height) = (html, provider, navigation, height);
        var dom = provider.GetRequiredService<TerminalDom>();
        dom.InputChanged += Invalidate;
        dom.FocusMoved += element =>
        {
            _focusVersion++;
            _reveal = element;
            Invalidate();
        };
        _renderer = new(provider, provider.GetRequiredService<ILoggerFactory>(), html);
        _renderer.Updated += Invalidate;
        _html.Invalidated += Invalidate;
    }

    public static async Task<TesseraBlazorSession> OpenAsync<T>(int width, int height,
        Action<IServiceCollection>? configureServices = null, ParameterView? parameters = null,
        CancellationToken cancellationToken = default) where T : IComponent
    {
        var html = await new HtmlTerminalRenderer().OpenAsync("<!doctype html><head><base href='/'>"
            + "</head><body></body>", new Uri(TerminalNavigation.AppAddress), width, height, cancellationToken);
        ServiceProvider? provider = null;
        TesseraBlazorSession? session = null;
        try
        {
            var navigation = new TerminalNavigation(html);
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(Dispatcher.CreateDefault());
            services.AddSingleton(new TerminalDom(html));
            services.AddSingleton<IJSRuntime, TerminalJSRuntime>();
            services.AddSingleton<NavigationManager>(navigation);
            services.AddSingleton<INavigationInterception>(navigation);
            services.AddSingleton<IScrollToLocationHash>(navigation);
            configureServices?.Invoke(services);
            provider = services.BuildServiceProvider();
            session = new(html, provider, navigation, height);
            await session._renderer.Dispatcher.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                session._renderer.Mount<T>(parameters ?? ParameterView.Empty);
                foreach (var el in html.Document.QuerySelectorAll("[autofocus]").OfType<IHtmlElement>())
                    if (html.Focus(el)) break;
            });
            return session;
        }
        catch
        {
            if (session is not null) await session.DisposeAsync();
            else
            {
                html.Dispose();
                if (provider is not null) await provider.DisposeAsync();
            }
            throw;
        }
    }

    private void Invalidate() => Interlocked.Exchange(ref _dirty, 1);

    public Task<bool> HandleKeyAsync(KeyPressEvent key) => _renderer.Dispatcher.InvokeAsync(() =>
    {
        _renderer.CheckError();
        var focusVersion = _focusVersion;
        var focused = _html.Document.ActiveElement;
        bool consumed = _html.HandleKey(key);
        if (_focusVersion == focusVersion && _html.Document.ActiveElement != focused) _reveal = _html.Document.ActiveElement;
        if (!consumed && key.Key is ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            _top = Math.Max(0, _top + (key.Key == ConsoleKey.PageUp ? -_height : _height));
            _reveal = null;
            Invalidate();
            consumed = true;
        }
        _renderer.CheckError();
        return consumed;
    });

    public Task ResizeAsync(int width, int height) => _renderer.Dispatcher.InvokeAsync(() =>
    {
        _html.Resize(width, height);
        _height = height;
    });

    public Task<CellBuffer> RenderAsync(CancellationToken cancellationToken = default) =>
        _renderer.Dispatcher.InvokeAsync(() => PaintAsync(cancellationToken));

    /// <summary>Returns a new frame when the document changed or an animation is due.</summary>
    public Task<CellBuffer?> RenderIfDueAsync(CancellationToken token = default) =>
        _renderer.Dispatcher.InvokeAsync(async () =>
            Volatile.Read(ref _dirty) != 0 || _renderer.ImageSourcesMayHaveChanged || _html.AnimationFrameDue
                ? await PaintAsync(token) : null);

    private async Task<CellBuffer> PaintAsync(CancellationToken token)
    {
        _renderer.CheckError();
        await _renderer.RefreshImagesIfNeededAsync(token);
        Interlocked.Exchange(ref _dirty, 0);
        if (_navigation.LocationChangedSincePaint)
        {
            _navigation.LocationChangedSincePaint = false;
            _top = 0;
            _reveal = _navigation.ScrollTarget is { } id ? _html.Document.GetElementById(id) : null;
        }
        var (frame, top) = _html.RenderViewport(_top, _reveal, token);
        _top = top;
        _reveal = null;
        return frame;
    }

    public ValueTask DisposeAsync() => new(_renderer.Dispatcher.InvokeAsync(DisposeCoreAsync));

    private async Task DisposeCoreAsync()
    {
        _renderer.Updated -= Invalidate;
        _html.Invalidated -= Invalidate;
        try { await _renderer.DisposeAsync(); }
        finally
        {
            try { await _provider.DisposeAsync(); }
            finally { _html.Dispose(); }
        }
    }
}

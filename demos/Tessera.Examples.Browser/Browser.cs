using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Html;

namespace Tessera.Examples.Browser;

/// <summary>A single tab. History stores addresses; the current page owns a live DOM.</summary>
internal sealed class Browser(HttpClient http) : IDisposable
{
    private readonly HtmlTerminalRenderer _renderer = new(http);
    private readonly List<Uri> _history = [];
    private HtmlTerminalSession? _page;
    private int _index = -1;
    private string? _destination;
    private IElement? _reveal;
    private int _top;
    private int _width = 80, _height = 22;

    public bool AnimationFrameDue => _page?.AnimationFrameDue == true;
    public Uri? Address => _index >= 0 ? _history[_index] : null;
    public string? Status { get; private set; }
    public string? FocusedLink => (_page?.Document.ActiveElement as IHtmlAnchorElement)?.Href;

    public void Resize(int width, int height)
    {
        (_width, _height) = (width, height);
        _page?.Resize(width, height);
    }

    public CellBuffer? Render(CancellationToken token)
    {
        if (_page is null) return null;
        var (frame, top) = _page.RenderViewport(_top, _reveal, token);
        _reveal = null;
        _top = top;
        return frame;
    }

    public async Task OpenAsync(string address, CancellationToken token)
    {
        address = address.Trim();
        if (address.Length == 0) return;
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri))
        {
            try { uri = new Uri(Path.GetFullPath(address)); }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                Status = ex.Message;
                return;
            }
        }
        await NavigateAsync(uri, null, token);
    }

    public Task TravelAsync(int delta, CancellationToken token)
    {
        int index = _index + delta;
        if (index >= 0 && index < _history.Count)
            return NavigateAsync(_history[index], index, token);
        Status = delta < 0 ? "No previous page." : delta > 0 ? "No next page." : "Open a page first.";
        return Task.CompletedTask;
    }

    public async Task<bool> HandleKeyAsync(KeyPressEvent key, CancellationToken token)
    {
        Status = null;
        var focused = _page?.Document.ActiveElement;
        if (_page?.HandleKey(key) == true)
        {
            if (focused != _page.Document.ActiveElement) _reveal = _page.Document.ActiveElement;
            if (_destination is { } href)
            {
                _destination = null;
                if (!Uri.TryCreate(href, UriKind.Absolute, out var uri))
                    Status = "Invalid navigation address.";
                else if (uri.IsFile && Address?.IsFile != true)
                    Status = "Web pages cannot open local files.";
                else
                    await NavigateAsync(uri, null, token);
            }
            return true;
        }
        switch (key.Key)
        {
            case ConsoleKey.DownArrow: _top = (int)Math.Min(int.MaxValue, (long)_top + 1); break;
            case ConsoleKey.UpArrow: _top = Math.Max(0, _top - 1); break;
            case ConsoleKey.PageDown: _top = (int)Math.Min(int.MaxValue, (long)_top + _height); break;
            case ConsoleKey.PageUp: _top = Math.Max(0, _top - _height); break;
            case ConsoleKey.Home: _top = 0; break;
            case ConsoleKey.End: _top = int.MaxValue; break;
            default: return false;
        }
        return true;
    }

    private async Task NavigateAsync(Uri uri, int? historyIndex, CancellationToken token)
    {
        try
        {
            // Fragment navigation keeps the live DOM, including edits and focus.
            bool sameDocument = uri.Equals(Address) && (uri.Fragment != Address?.Fragment || uri.Fragment.Length > 0)
                && historyIndex != _index;
            if (!sameDocument)
            {
                var loaded = await LoadAsync(uri, token);
                if (loaded is null) return;
                _page?.Dispose();
                (uri, _page) = loaded.Value;
                _page.LinkActivated += OnLink;
                _page.FormSubmitted += OnFormSubmitted;
            }
            if (historyIndex is { } index)
            {
                _index = index;
                _history[index] = uri;
            }
            else
            {
                _history.RemoveRange(_index + 1, _history.Count - _index - 1);
                _history.Add(uri);
                _index++;
            }
            _top = 0;
            _reveal = uri.Fragment.Length > 1
                ? _page!.Document.GetElementById(Uri.UnescapeDataString(uri.Fragment[1..]))
                : _page!.Document.ActiveElement;
            Status = null;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { Status = "Page request timed out."; }
        catch (Exception ex) when (ex is InvalidDataException or IOException or HttpRequestException or UnauthorizedAccessException or InvalidOperationException)
        {
            Status = ex.Message;
        }
    }

    private async Task<(Uri Address, HtmlTerminalSession Session)?> LoadAsync(Uri uri, CancellationToken token)
    {
        if (uri.IsFile && uri.Host.Length == 0)
        {
            if (Path.GetExtension(uri.LocalPath).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".tga" or ".psd" or ".hdr")
            {
                using var stream = File.OpenRead(uri.LocalPath);
                return (uri, await _renderer.OpenImageAsync(stream, uri, _width, _height, token));
            }
            return (uri, await _renderer.OpenFileAsync(uri.LocalPath, _width, _height, token));
        }
        else if (uri.Scheme is "http" or "https")
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(http.Timeout);
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            uri = response.RequestMessage!.RequestUri!;
            if (mediaType?.StartsWith("image/", StringComparison.Ordinal) == true)
            {
                using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                return (uri, await _renderer.OpenImageAsync(stream, uri, _width, _height, timeout.Token));
            }
            if (mediaType is not (null or "text/html" or "application/xhtml+xml"))
            {
                Status = $"Cannot display {mediaType}.";
                return null;
            }
            var html = await response.Content.ReadAsStringAsync(timeout.Token);
            return (uri, await _renderer.OpenAsync(html, uri, _width, _height, token));
        }
        else
        {
            Status = "Enter a local file path or an HTTP(S) URL.";
            return null;
        }
    }

    private void OnLink(string href) => _destination = href;
    private void OnFormSubmitted(HtmlFormSubmitEvent submission)
    {
        if (submission.Method != "get")
            Status = "This browser supports GET forms only.";
        else if (submission.GetNavigationAddress() is { } address)
            _destination = address.AbsoluteUri;
        else
            Status = "Invalid form action.";
    }

    public void Dispose() => _page?.Dispose();
}

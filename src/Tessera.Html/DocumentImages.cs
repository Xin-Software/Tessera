using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using StbImageNext;

namespace Tessera.Html;

/// <summary>Decoded resources belong to one document. Painting only consults the cache.</summary>
internal sealed class DocumentImages(bool allowLocalFiles, HttpClient? http)
{
    private const int MaxEncodedBytes = 8 * 1024 * 1024;
    private const int MaxImagePixels = 12_000_000;
    private const int MaxPagePixels = 16_000_000;
    private const int MaxSources = 64;
    private readonly Dictionary<string, ImageResult?> _cache = new(StringComparer.Ordinal);

    public ImageResult? Find(IHtmlImageElement element) =>
        Source(element) is { } src ? _cache.GetValueOrDefault(src) : null;

    private static string? Source(IHtmlImageElement image)
    {
        var src = image.GetAttribute("src")?.Trim();
        if (string.IsNullOrEmpty(src)) return null;
        return src.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? src : image.Source;
    }

    public async Task RefreshAsync(IDocument document, CancellationToken token)
    {
        var sources = document.QuerySelectorAll("img[src]").OfType<IHtmlImageElement>()
            .Select(Source).OfType<string>().Distinct(StringComparer.Ordinal).Take(MaxSources).ToArray();
        foreach (var old in _cache.Keys.Except(sources).ToArray()) _cache.Remove(old);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        if (http is not null) deadline.CancelAfter(http.Timeout);
        int remaining = MaxPagePixels - _cache.Values.OfType<ImageResult>().Sum(i => i.Width * i.Height);
        foreach (var src in sources)
        {
            token.ThrowIfCancellationRequested();
            if (remaining == 0 || deadline.IsCancellationRequested) break;
            if (_cache.ContainsKey(src)) continue;
            ImageResult? image;
            try { image = await LoadAsync(src, Math.Min(remaining, MaxImagePixels), deadline.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { break; }
            token.ThrowIfCancellationRequested();
            _cache[src] = image;
            if (image is not null) remaining -= image.Width * image.Height;
        }
    }

    private async Task<ImageResult?> LoadAsync(string source, int pixelLimit, CancellationToken token)
    {
        try
        {
            if (source.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                int comma = source.IndexOf(',');
                if (comma < 0 || !source.AsSpan(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
                    || source.Length - comma - 1 > 4 * ((MaxEncodedBytes + 2) / 3)) return null;
                using var data = new MemoryStream(Convert.FromBase64String(source[(comma + 1)..]));
                return data.Length <= MaxEncodedBytes ? Decode(data, pixelLimit) : null;
            }
            if (!Uri.TryCreate(source, UriKind.Absolute, out var uri)) return null;
            if (allowLocalFiles && uri.IsFile && uri.Host.Length == 0)
            {
                var file = new FileInfo(uri.LocalPath);
                if (!file.Exists || file.Length is 0 or > MaxEncodedBytes) return null;
                using var stream = file.OpenRead();
                return await ReadImageAsync(stream, pixelLimit, token).ConfigureAwait(false);
            }
            if (http is null || uri.Scheme is not ("http" or "https")) return null;
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxEncodedBytes) return null;
            using var body = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return await ReadImageAsync(body, pixelLimit, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException or FormatException) { return null; }
    }

    public async Task SetDocumentImageAsync(IHtmlImageElement element, Stream content, CancellationToken token)
    {
        var image = await ReadImageAsync(content, MaxImagePixels, token).ConfigureAwait(false);
        _cache[Source(element)!] = image ?? throw new InvalidDataException("Unsupported or invalid image, or image exceeds the size limit.");
    }

    private static async Task<ImageResult?> ReadImageAsync(Stream body, int pixelLimit, CancellationToken token)
    {
        if (body.CanSeek && body.Length - body.Position > MaxEncodedBytes) return null;
        using var encoded = new MemoryStream();
        byte[] buffer = new byte[16384];
        int count;
        while ((count = await body.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            if (encoded.Length + count > MaxEncodedBytes) return null;
            encoded.Write(buffer, 0, count);
        }
        encoded.Position = 0;
        return Decode(encoded, pixelLimit);
    }

    private static ImageResult? Decode(Stream stream, int pixelLimit)
    {
        try
        {
            var info = ImageInfo.FromStream(stream);
            if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > pixelLimit) return null;
            stream.Position = 0;
            return ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        }
        // The decoder also throws plain Exception for malformed data.
        catch (Exception ex) when (ex is not (OutOfMemoryException or OperationCanceledException)) { return null; }
    }

    public void Clear() => _cache.Clear();
}

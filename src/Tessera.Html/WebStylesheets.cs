using System.Net;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Io;

namespace Tessera.Html;

// Keep the native link processor (cascade order, media, base URI) and restrict
// its transport to stylesheet requests. DocumentImages owns bitmap downloads.
internal sealed class StylesheetLoader(IBrowsingContext context) : DefaultResourceLoader(context,
    request => Uri.TryCreate(request.Address.Href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
{
    private readonly DefaultResourceLoader _skip = new(context, _ => false);
    public override IDownload FetchAsync(ResourceRequest request) =>
        request.Source.LocalName == "link" &&
        (request.Source.GetAttribute("rel") ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Contains("stylesheet", StringComparer.OrdinalIgnoreCase)
            ? base.FetchAsync(request) : _skip.FetchAsync(request);
}

internal sealed class WebStylesheets(HttpClient client, CancellationToken pageToken) : BaseRequester
{
    private const int MaxSheetBytes = 1024 * 1024;
    private int _requests;
    public override bool SupportsProtocol(string protocol) => protocol is "http" or "https";

    protected override async Task<IResponse?> PerformRequestAsync(Request request, CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _requests) > 32) return null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, pageToken);
        deadline.CancelAfter(client.Timeout);
        var token = deadline.Token;
        try
        {
            using var response = await client.GetAsync(request.Address.Href, HttpCompletionOption.ResponseHeadersRead, token);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxSheetBytes) return null;
            await response.Content.LoadIntoBufferAsync(MaxSheetBytes, token);
            var bytes = await response.Content.ReadAsByteArrayAsync(token);
            return new DefaultResponse
            {
                Address = new Url(response.RequestMessage?.RequestUri?.AbsoluteUri ?? request.Address.Href),
                StatusCode = HttpStatusCode.OK, Headers = { [HeaderNames.ContentType] = "text/css" },
                Content = new MemoryStream(bytes, writable: false)
            };
        }
        catch (OperationCanceledException) when (!pageToken.IsCancellationRequested && !cancellationToken.IsCancellationRequested) { return null; }
        catch (Exception ex) when (ex is IOException or HttpRequestException) { return null; }
    }
}

using System.Net;
using AngleSharp.Io;

namespace Tessera.Html;

internal sealed class LocalStylesheetRequester : BaseRequester
{
    public override bool SupportsProtocol(string protocol) => protocol.Equals("file", StringComparison.OrdinalIgnoreCase);

    protected override Task<IResponse?> PerformRequestAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Uri.TryCreate(request.Address.Href, UriKind.Absolute, out var uri) || !uri.IsFile || uri.Host.Length > 0)
            return Task.FromResult<IResponse?>(null);
        try
        {
            return Task.FromResult<IResponse?>(new DefaultResponse
            {
                Address = request.Address,
                StatusCode = HttpStatusCode.OK,
                Headers = { [HeaderNames.ContentType] = "text/css" },
                Content = File.OpenRead(uri.LocalPath)
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return Task.FromResult<IResponse?>(null);
        }
    }
}

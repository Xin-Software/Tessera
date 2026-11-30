using System.Net;
using AngleSharp.Io;

namespace Tessera.Html;

internal sealed class LocalStylesheetRequester : BaseRequester
{
    public override bool SupportsProtocol(string protocol) => protocol.Equals("file", StringComparison.OrdinalIgnoreCase);

    protected override Task<IResponse?> PerformRequestAsync(Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = new Uri(request.Address.Href).LocalPath;
        try
        {
            return Task.FromResult<IResponse?>(new DefaultResponse
            {
                Address = request.Address,
                StatusCode = HttpStatusCode.OK,
                Headers = { [HeaderNames.ContentType] = "text/css" },
                Content = File.OpenRead(path)
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult<IResponse?>(null);
        }
    }
}

namespace Tessera.Demo.Desktui.Apps.FileManager;

internal static class FilePreview
{
    private const int Limit = 8192;
    public static async Task<(string Info, string Text, bool CanEdit)> ReadAsync(FileInfo file)
    {
        try
        {
            file.Refresh();
            if (file.LinkTarget is not null)
            {
                if (file.ResolveLinkTarget(true) is not FileInfo target) return ("Link target is unavailable.", "", false);
                file = target;
            }
            long length = file.Length;
            if (length == 0) return ("0 bytes reported · no preview", "", true);
            var buffer = new byte[Math.Min(length, Limit)];
            await using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            int count = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
            var (_, text) = TextFileEncoding.Decode(buffer, count, complete: count >= length);
            return ($"{length:N0} bytes" + (length > count ? $" · first {count:N0} bytes" : ""),
                text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    "), true);
        }
        catch (InvalidDataException ex) { return (ex.Message, "", false); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        { return (ex.Message, "", false); }
    }
}

using System.Diagnostics;
using System.Text;

namespace Tessera.Demo.Desktui.Apps.TextEditor;

internal sealed record NotepadFile(string Path, Encoding Encoding, byte[] Original)
{
    public static async Task<(NotepadFile File, string Text)> OpenAsync(string path)
    {
        await RequireRegularFileAsync(path);
        byte[] bytes = await File.ReadAllBytesAsync(path);
        var (encoding, text) = TextFileEncoding.Decode(bytes, bytes.Length, complete: true);
        return (new(path, encoding, bytes), text);
    }

    private static async Task RequireRegularFileAsync(string path)
    {
        // Devices and FIFOs can block indefinitely when opened, even when their reported size is zero.
        if (OperatingSystem.IsWindows())
        {
            if ((File.GetAttributes(path) & (FileAttributes.Device | FileAttributes.Directory)) == 0) return;
        }
        else
        {
            string test = File.Exists("/usr/bin/test") ? "/usr/bin/test" : "/bin/test";
            using var probe = Process.Start(new ProcessStartInfo(test)
            {
                UseShellExecute = false, ArgumentList = { "-f", path }
            })!;
            await probe.WaitForExitAsync();
            if (probe.ExitCode == 0) return;
        }
        throw new IOException("Choose an accessible regular file.");
    }

    public static async Task<NotepadFile> SaveAsync(string path, NotepadFile? source, string text)
    {
        var encoding = source?.Encoding ?? TextFileEncoding.Utf8;
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];
        if (source is null || path != source.Path)
        {
            // Publish the complete new file without overwriting a name that already exists.
            string temp = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, $".desktui-{Guid.NewGuid():N}.tmp");
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            var stream = new FileStream(temp, options);
            try
            {
                await using (stream) await stream.WriteAsync(bytes);
                File.Move(temp, path);
            }
            finally { File.Delete(temp); }
        }
        else
        {
            await RequireRegularFileAsync(path);
            // Keep the inode, permissions, ACLs and links when updating a host configuration file.
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            if (stream.Length != source.Original.Length) throw Changed();
            var current = new byte[source.Original.Length];
            await stream.ReadExactlyAsync(current);
            if (!current.AsSpan().SequenceEqual(source.Original)) throw Changed();
            try { await ReplaceAsync(stream, bytes); }
            catch (IOException)
            {
                await ReplaceAsync(stream, current);
                throw;
            }
        }
        return new(path, encoding, bytes);
    }

    private static IOException Changed() => new("The file changed on disk. Use Save as to keep your edits separately.");
    private static async Task ReplaceAsync(FileStream stream, byte[] bytes)
    {
        stream.Position = 0;
        await stream.WriteAsync(bytes);
        stream.SetLength(bytes.Length);
        await stream.FlushAsync();
    }
}

using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Tessera.Core.Interactivity.Events;

namespace Tessera.Demo.Desktui.Apps.TerminalApp;

// All operations are serialized by the desktop input loop. The private server owns the PTY.
internal sealed class ShellPane : IAsyncDisposable
{
    private DirectoryInfo? _socketDirectory;
    private (int Width, int Height) _size;
    private string _workingDirectory = Environment.CurrentDirectory;
    private char? _highSurrogate;
    public bool Running { get; private set; }
    public PaneText Screen { get; private set; } = PaneText.Empty;
    public string Status { get; private set; } = "";

    public async Task StartAsync(string directory, int width, int height, CancellationToken token)
    {
        Screen = PaneText.Empty;
        _highSurrogate = null;
        if (OperatingSystem.IsWindows())
        {
            Status = "The shell pane needs Unix and tmux. Run Desktui inside WSL to use it on Windows.";
            return;
        }
        try
        {
            _socketDirectory ??= Directory.CreateTempSubdirectory("desktui-");
            _workingDirectory = directory;
            var result = await RunAsync(token, "new-session", "-d", "-s", "desktop", "-x", width.ToString(), "-y", height.ToString(),
                ";", "set-option", "status", "off");
            Running = result.Exit == 0;
            Status = Running ? "" : result.Error.Trim();
            _size = (width, height);
        }
        catch (Win32Exception ex) { Status = $"Could not start tmux. Check the directory and tmux on PATH. {ex.Message}"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status = ex.Message; }
        finally { _workingDirectory = Path.GetTempPath(); }
    }

    public async Task CaptureAsync(int width, int height, CancellationToken token)
    {
        if (_size != (width, height))
        {
            await RunAsync(token, "resize-window", "-x", width.ToString(), "-y", height.ToString());
            _size = (width, height);
        }
        var result = await RunAsync(token, "display-message", "-p", "#{cursor_x} #{cursor_y} #{cursor_flag}",
            ";", "capture-pane", "-p");
        if (result.Exit != 0)
        {
            Running = false;
            Status = "Shell ended. Enter opens a new shell here.";
            return;
        }
        var lines = result.Output.TrimEnd('\n').Split('\n');
        var cursor = lines[0].Split(' ');
        var rows = lines.Skip(1).ToList();
        if (cursor.Length == 3 && cursor[2] == "1" && int.TryParse(cursor[0], out int x) &&
            int.TryParse(cursor[1], out int y) && x >= 0 && x < width && y >= 0 && y < height)
        {
            while (rows.Count <= y) rows.Add("");
            // Tessera represents one Unicode scalar per cell. Keep surrogate pairs intact when splitting a line.
            var line = rows[y];
            int index = 0, cells = 0;
            while (index < line.Length && cells < x)
            {
                index += char.IsSurrogatePair(line, index) ? 2 : 1;
                cells++;
            }
            line = line.PadRight(index + Math.Max(0, x - cells) + 1);
            index += Math.Max(0, x - cells);
            int end = index + (char.IsSurrogatePair(line, index) ? 2 : 1);
            Screen = new(string.Join('\n', rows.Take(y).Append(line[..index])),
                line[index..end], string.Join('\n', rows.Skip(y + 1).Prepend(line[end..])));
        }
        else Screen = new(string.Join('\n', rows), "", "");
    }

    public async Task SendAsync(KeyPressEvent key, CancellationToken token)
    {
        // Hex encoding keeps arbitrary typed text literal, including tmux command separators.
        if (!char.IsControl(key.Char) && (key.Modifiers & (ConsoleModifiers.Alt | ConsoleModifiers.Control)) == 0)
        {
            if (char.IsHighSurrogate(key.Char)) { _highSurrogate = key.Char; return; }
            string literal = _highSurrogate is { } high && char.IsLowSurrogate(key.Char)
                ? new string([high, key.Char]) : key.Char.ToString();
            _highSurrogate = null;
            var bytes = Encoding.UTF8.GetBytes(literal);
            await RunAsync(token, ["send-keys", "-H", .. bytes.Select(b => b.ToString("x2"))]);
            return;
        }
        string? name = key.Key switch
        {
            ConsoleKey.UpArrow => "Up", ConsoleKey.DownArrow => "Down", ConsoleKey.LeftArrow => "Left", ConsoleKey.RightArrow => "Right",
            ConsoleKey.PageUp => "PPage", ConsoleKey.PageDown => "NPage", ConsoleKey.Backspace => "BSpace",
            ConsoleKey.Tab when key.Modifiers.HasFlag(ConsoleModifiers.Shift) => "BTab",
            ConsoleKey.Tab or ConsoleKey.Enter or ConsoleKey.Escape or ConsoleKey.Delete or ConsoleKey.Home or ConsoleKey.End
                or ConsoleKey.Insert => key.Key.ToString(),
            >= ConsoleKey.A and <= ConsoleKey.Z => key.Key.ToString().ToLowerInvariant(),
            >= ConsoleKey.F4 and <= ConsoleKey.F12 => key.Key.ToString(),
            _ => null
        };
        if (name is null) return;
        if (key.Modifiers.HasFlag(ConsoleModifiers.Control)) name = "C-" + name;
        if (key.Modifiers.HasFlag(ConsoleModifiers.Alt)) name = "M-" + name;
        await RunAsync(token, "send-keys", name);
    }

    private async Task<(int Exit, string Output, string Error)> RunAsync(CancellationToken token, params string[] args)
    {
        var start = new ProcessStartInfo("tmux")
        {
            UseShellExecute = false, WorkingDirectory = _workingDirectory,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        start.Environment.Remove("TMUX");
        foreach (string arg in new[] { "-S", Path.Combine(_socketDirectory!.FullName, "socket"), "-f", "/dev/null" }.Concat(args))
            start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync(token);
        var error = process.StandardError.ReadToEndAsync(token);
        await process.WaitForExitAsync(token);
        return (process.ExitCode, await output, await error);
    }

    public async ValueTask DisposeAsync()
    {
        if (_socketDirectory is null) return;
        try
        {
            if (File.Exists(Path.Combine(_socketDirectory.FullName, "socket")))
                await RunAsync(CancellationToken.None, "kill-server");
        }
        finally
        {
            File.Delete(Path.Combine(_socketDirectory.FullName, "socket"));
            _socketDirectory.Delete();
        }
    }
}

using Tessera.Desktui;
using Tessera.Core.Interactivity.Events;

namespace Tessera.Demo.Desktui.Apps.TerminalApp;

internal sealed record PaneText(string Before, string Cursor, string After)
{
    public static PaneText Empty { get; } = new("", "", "");
}

internal sealed class TerminalRuntime : AppRuntime
{
    private readonly ShellPane _shell = new();
    private long _nextCapture;
    private bool _start;
    private WindowBounds _lastBounds;
    public PaneText Screen { get; private set; } = PaneText.Empty;
    public string Status { get; private set; } = "";

    public override void Activated() { _start = true; _nextCapture = 0; }

    public override async ValueTask UpdateAsync(Desktop desktop, AppWindow window, CancellationToken token)
    {
        int width = Math.Clamp(window.Columns, 1, 500);
        int height = Math.Clamp(window.Bounds.Height - 3, 1, 200);
        if (_start)
        {
            _start = false;
            if (!_shell.Running) await _shell.StartAsync(desktop.DirectoryPath, width, height, token);
        }
        if (Environment.TickCount64 < _nextCapture && _lastBounds == window.Bounds) return;
        _lastBounds = window.Bounds;
        _nextCapture = Environment.TickCount64 + 180;
        if (_shell.Running) await _shell.CaptureAsync(width, height, token);
        if (Screen == _shell.Screen && Status == _shell.Status) return;
        Screen = _shell.Screen;
        Status = _shell.Status;
        desktop.Notify();
    }

    public override async ValueTask<bool> HandleKeyAsync(Desktop desktop, AppWindow window, KeyPressEvent key, CancellationToken token)
    {
        if (_start) await UpdateAsync(desktop, window, token);
        if (_shell.Running) { await _shell.SendAsync(key, token); _nextCapture = 0; }
        else if (key.Key == ConsoleKey.Enter) Activated();
        else if (key.Key == ConsoleKey.Escape) desktop.ShowLauncher();
        return true;
    }

    public override ValueTask DisposeAsync() => _shell.DisposeAsync();
}

using Tessera.Core.Interactivity.Events;

namespace Tessera.Desktui;

public readonly record struct WindowBounds(int Left, int Top, int Width, int Height)
{
    // Tessera's CSS viewport measures an 8 × 16 pixel terminal cell.
    public string Style => $"left:{Left * 8}px;top:{Top * 16}px;width:{Width * 8}px;height:{Height * 16}px";
}

public sealed class Desktop : IAsyncDisposable
{
    private readonly List<DesktopApp> _opened = [];
    private readonly List<DesktopApp> _recent = [];
    private readonly HashSet<DesktopApp> _maximized = [];
    private readonly Dictionary<DesktopApp, AppRuntime?> _runtimes = [];
    private readonly Dictionary<DesktopApp, WindowBounds> _tiles = [];
    public IReadOnlyList<DesktopApp> Apps { get; }
    public IReadOnlyList<DesktopApp> Opened => _opened;
    public DesktopApp? Active { get; private set; }
    public string DirectoryPath { get; set; }
    public int Width { get; private set; } = 80;
    public int Height { get; private set; } = 24;
    public bool Compact => Width < 70 || Height < 20;
    public bool ConfirmingQuit { get; private set; }
    public event Action? Changed;
    internal event Action? QuitRequested;

    public Desktop(string directory, IEnumerable<DesktopApp> apps)
    {
        DirectoryPath = directory;
        Apps = Array.AsReadOnly(apps.ToArray());
        if (Apps.DistinctBy(a => a.Id, StringComparer.OrdinalIgnoreCase).Count() != Apps.Count ||
            Apps.Where(a => a.Shortcut.HasValue).GroupBy(a => a.Shortcut).Any(g => g.Count() > 1))
            throw new ArgumentException("App IDs and assigned shortcuts must be unique.", nameof(apps));
    }

    public void Open(DesktopApp app)
    {
        if (!Apps.Contains(app)) throw new ArgumentException("This app is not registered.", nameof(app));
        if (!_runtimes.ContainsKey(app))
        {
            _runtimes.Add(app, app.CreateRuntime?.Invoke());
            _opened.Add(app);
        }
        Active = app;
        ConfirmingQuit = false;
        _recent.Remove(app);
        _recent.Add(app);
        _runtimes[app]?.Activated();
        Arrange();
    }

    public void ShowLauncher()
    {
        Active = null;
        ConfirmingQuit = false;
        Arrange();
    }

    public void Minimize()
    {
        if (Active is null) return;
        _recent.Remove(Active);
        if (_recent.LastOrDefault() is { } next) Open(next);
        else ShowLauncher();
    }

    public void FocusNext()
    {
        var apps = _opened.Where(_recent.Contains).ToArray();
        if (apps.Length > 0) Open(apps[(Array.IndexOf(apps, Active) + 1) % apps.Length]);
    }

    public void MoveTileNext()
    {
        if (Active is null || _recent.Count < 2) return;
        int current = _opened.IndexOf(Active);
        int next = (current + 1) % _opened.Count;
        while (!_recent.Contains(_opened[next])) next = (next + 1) % _opened.Count;
        (_opened[current], _opened[next]) = (_opened[next], _opened[current]);
        Arrange();
    }

    public bool Maximized(DesktopApp app) => _maximized.Contains(app);
    public void ToggleSize()
    {
        if (Active is null || Compact) return;
        if (!_maximized.Add(Active)) _maximized.Remove(Active);
        Arrange();
    }

    public void Resize(int width, int height)
    {
        (Width, Height) = (Math.Max(1, width), Math.Max(1, height));
        Arrange();
    }

    private WindowBounds WorkArea => new(0, 1, Width, Math.Max(1, Height - 2));

    private void Arrange()
    {
        _tiles.Clear();
        if (Active is not null)
        {
            if (Compact || Maximized(Active)) _tiles.Add(Active, WorkArea);
            else TileWindows();
        }
        Notify();
    }

    private void TileWindows()
    {
        // Keep the launch order stable as focus changes. Page whole groups when tiles would be too small.
        var apps = _opened.Where(_recent.Contains).ToArray();
        int columns = Math.Min(apps.Length, Math.Max(1, Width / 40));
        int capacity = columns * Math.Max(1, WorkArea.Height / 12);
        int first = Array.IndexOf(apps, Active) / capacity * capacity;
        int count = Math.Min(capacity, apps.Length - first);
        int rows = (count + columns - 1) / columns;
        for (int i = 0; i < count; i++)
        {
            int row = i / columns, column = i % columns;
            int inRow = Math.Min(columns, count - row * columns);
            int left = column * Width / inRow, right = (column + 1) * Width / inRow;
            int top = row * WorkArea.Height / rows, bottom = (row + 1) * WorkArea.Height / rows;
            _tiles.Add(apps[first + i], new(left, top + 1, right - left, bottom - top));
        }
    }

    public bool Visible(DesktopApp app) => _tiles.ContainsKey(app);
    public WindowBounds Bounds(DesktopApp app) => _tiles.GetValueOrDefault(app, WorkArea);
    public AppWindow Window(DesktopApp app) =>
        new(app, Bounds(app), Active == app && !ConfirmingQuit, Visible(app), _runtimes.GetValueOrDefault(app));

    internal async ValueTask UpdateAsync(CancellationToken token)
    {
        for (int i = 0; i < _opened.Count; i++)
        {
            var app = _opened[i];
            if (Visible(app) && _runtimes[app] is { } runtime)
                await runtime.UpdateAsync(this, Window(app), token);
        }
    }

    public async ValueTask<bool> HandleKeyAsync(KeyPressEvent key, CancellationToken token = default)
    {
        if (ConfirmingQuit)
        {
            if (key.Key == ConsoleKey.Escape) { CancelQuit(); return true; }
            return false;
        }
        switch (key.Key)
        {
            case ConsoleKey.F4: ShowLauncher(); return true;
            case ConsoleKey.F5: ToggleSize(); return true;
            case ConsoleKey.F6: Minimize(); return true;
            case ConsoleKey.F8 when key.Modifiers.HasFlag(ConsoleModifiers.Shift): MoveTileNext(); return true;
            case ConsoleKey.F8: FocusNext(); return true;
            case ConsoleKey.F10: RequestQuit(); return true;
        }
        if (Apps.FirstOrDefault(a => a.Shortcut == key.Key) is { } launch) { Open(launch); return true; }
        return Active is { } app && _runtimes[app] is { } runtime &&
            await runtime.HandleKeyAsync(this, Window(app), key, token);
    }

    internal void RequestQuit()
    {
        if (ConfirmingQuit) return;
        if (_opened.FirstOrDefault(a => _runtimes[a]?.Busy == true) is { } busy) { Open(busy); return; }
        if (_opened.FirstOrDefault(a => _runtimes[a]?.QuitWarning is not null) is { } dirty)
        {
            Open(dirty);
            ConfirmingQuit = true;
            Notify();
        }
        else QuitRequested?.Invoke();
    }

    internal IEnumerable<string> QuitWarnings => _opened.Select(a => _runtimes[a]?.QuitWarning).OfType<string>();
    internal void ConfirmQuit() { if (ConfirmingQuit) QuitRequested?.Invoke(); }
    internal void CancelQuit() { ConfirmingQuit = false; Notify(); }
    public void Notify() => Changed?.Invoke();
    public async ValueTask DisposeAsync()
    {
        foreach (var runtime in _runtimes.Values.OfType<AppRuntime>()) await runtime.DisposeAsync();
        _runtimes.Clear();
    }
}

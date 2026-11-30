using System.Text;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Nodes;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Examples.FileExplorer;

// The same node dispatch and cell rendering boundary serves the terminal and tests.
public sealed class Explorer : IEventHandler<KeyPressEvent>, IEventHandler<ResizeEvent>
{
    private readonly Node root;
    private readonly EventDispatcher dispatcher;
    private string directory;
    private Entry[] allEntries = [];
    private Entry[] entries = [];
    private string filter = "";
    private string? error;
    private int selected;
    private int offset;
    private int width;
    private int height;

    public Explorer(string directory, int width, int height)
    {
        this.directory = Path.GetFullPath(directory);
        this.width = Math.Max(1, width);
        this.height = Math.Max(1, height);
        var graph = new NodeGraph();
        root = graph.Create();
        root.AddHandler<KeyPressEvent>(this);
        root.AddHandler<ResizeEvent>(this);
        var focus = new KeyFocusService();
        focus.Set(root);
        dispatcher = new EventDispatcher(focus);
        Load(this.directory);
    }

    public bool ExitRequested { get; private set; }

    public ValueTask KeyAsync(ConsoleKey key) => new QueuedEvent(new KeyPressEvent(key, '\0', 0)).DispatchAsync(dispatcher, root);
    public ValueTask ResizeAsync(int width, int height) => new QueuedEvent(new ResizeEvent(width, height)).DispatchAsync(dispatcher, root);
    public ValueTask DispatchAsync(QueuedEvent input, CancellationToken cancellationToken = default) => input.DispatchAsync(dispatcher, root, cancellationToken);

    public ValueTask<EventResult> HandleEventAsync(KeyPressEvent ev, CancellationToken cancellationToken = default)
    {
        switch (ev.Key)
        {
            case ConsoleKey.Escape: ExitRequested = true; break;
            case ConsoleKey.UpArrow: selected = Math.Max(0, selected - 1); break;
            case ConsoleKey.DownArrow: selected = Math.Min(entries.Length - 1, selected + 1); break;
            case ConsoleKey.Home: selected = 0; break;
            case ConsoleKey.End: selected = Math.Max(0, entries.Length - 1); break;
            case ConsoleKey.PageUp: selected = Math.Max(0, selected - VisibleRows); break;
            case ConsoleKey.PageDown: selected = Math.Min(Math.Max(0, entries.Length - 1), selected + VisibleRows); break;
            case ConsoleKey.Enter when entries.Length > 0 && entries[selected].IsDirectory: Load(entries[selected].Path); break;
            case ConsoleKey.Backspace:
                if (filter.Length > 0)
                {
                    filter = filter[..^1];
                    ApplyFilter();
                }
                else
                {
                    var parent = Directory.GetParent(directory);
                    if (parent is not null) Load(parent.FullName);
                }
                break;
            case ConsoleKey.R when ev.Modifiers.HasFlag(ConsoleModifiers.Control): Load(directory); break;
            default:
                if (!char.IsControl(ev.Char) && (ev.Modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt)) == 0)
                {
                    filter += ev.Char;
                    ApplyFilter();
                }
                break;
        }
        selected = Math.Max(0, selected);
        KeepSelectionVisible();
        return ValueTask.FromResult(EventResult.Stop);
    }

    public ValueTask<EventResult> HandleEventAsync(ResizeEvent ev, CancellationToken cancellationToken = default)
    {
        width = Math.Max(1, ev.Width);
        height = Math.Max(1, ev.Height);
        KeepSelectionVisible();
        return ValueTask.FromResult(EventResult.Continue);
    }

    private int VisibleRows => Math.Max(1, height - 5);

    private void ApplyFilter()
    {
        entries = allEntries.Where(entry => entry.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
        selected = 0;
        offset = 0;
    }

    private void KeepSelectionVisible()
    {
        if (selected < offset) offset = selected;
        if (selected >= offset + VisibleRows) offset = selected - VisibleRows + 1;
        offset = Math.Clamp(offset, 0, Math.Max(0, entries.Length - VisibleRows));
    }

    private void Load(string path)
    {
        try
        {
            var next = new DirectoryInfo(path).EnumerateFileSystemInfos()
                .Select(info => new Entry(info.FullName, info.Name, (info.Attributes & FileAttributes.Directory) != 0))
                .OrderByDescending(entry => entry.IsDirectory)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .ToArray();
            if (!string.Equals(directory, path, StringComparison.Ordinal)) filter = "";
            directory = path;
            allEntries = next;
            ApplyFilter();
            error = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            error = $"Cannot read directory: {ex.Message}";
        }
    }

    public CellBuffer Render()
    {
        var buffer = new CellBuffer(width, height);
        var background = new RgbaColor(12, 23, 38);
        var header = new RgbaColor(22, 51, 70);
        var highlight = new RgbaColor(34, 89, 105);
        var text = new RgbaColor(230, 240, 245);
        var muted = new RgbaColor(155, 180, 195);
        var accent = new RgbaColor(100, 215, 205);
        var folder = new RgbaColor(255, 205, 110);
        buffer.FillBackground(0, 0, width, height, background);
        buffer.FillBackground(0, 0, width, 1, header);
        WriteLine(buffer, 0, "  T E S S E R A   /   FILE EXPLORER     READ ONLY", accent, TextStyle.Bold);
        if (height > 1)
        {
            buffer.FillBackground(0, 1, width, 1, new RgbaColor(18, 39, 54));
            WriteLine(buffer, 1, $"  PATH  {directory}", text);
        }
        if (height > 2)
        {
            buffer.FillBackground(0, 2, width, 1, new RgbaColor(28, 61, 76));
            WriteLine(buffer, 2, $"  FILTER  [ {filter}_ ]", accent, TextStyle.Bold);
        }
        for (var row = 0; row < height - 5 && offset + row < entries.Length; row++)
        {
            var index = offset + row;
            var entry = entries[index];
            var y = row + 3;
            if (index == selected)
                buffer.FillBackground(0, y, width, 1, highlight);
            WriteLine(buffer, y, $"  {(index == selected ? '>' : ' ')} [{(entry.IsDirectory ? 'D' : 'F')}] {entry.Name}",
                entry.IsDirectory ? folder : text, index == selected ? TextStyle.Bold : TextStyle.None);
        }
        if (entries.Length == 0 && height > 5)
            WriteLine(buffer, 3, filter.Length > 0 ? "    No matching entries." : "    This directory is empty.", muted);
        if (height >= 4)
        {
            buffer.FillBackground(0, height - 2, width, 1, header);
            WriteLine(buffer, height - 2, error is null ? $"  {entries.Length} entries  |  {(entries.Length == 0 ? 0 : selected + 1)} selected" : $"  {error}",
                error is null ? accent : new RgbaColor(255, 150, 130));
        }
        if (height >= 2)
        {
            buffer.FillBackground(0, height - 1, width, 1, new RgbaColor(18, 39, 54));
            WriteLine(buffer, height - 1, "  Arrows select  Enter open  Backspace edit/up  Ctrl+R refresh  Esc quit", muted);
        }
        return buffer;
    }

    private static void WriteLine(CellBuffer buffer, int y, string text, RgbaColor color, TextStyle style = TextStyle.None)
    {
        var x = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (x >= buffer.Width) break;
            buffer.Write(x, y, rune.ToString(), color, buffer[x, y].Background, style);
            x++;
        }
    }

    private sealed record Entry(string Path, string Name, bool IsDirectory);
}

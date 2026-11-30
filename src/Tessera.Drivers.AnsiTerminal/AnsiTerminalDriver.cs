using System.Text;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Drivers.Abstractions;

namespace Tessera.Drivers.AnsiTerminal;

public sealed class AnsiTerminalDriver : IDisplayDriver
{
    private readonly TextWriter _writer;
    private readonly TextReader _reader;
    private bool _initialized;

    private Cell[,]? _lastFrame;
    private int _lastWidth;
    private int _lastHeight;

    public AnsiTerminalDriver() : this(Console.Out, Console.In)
    {
    }

    public AnsiTerminalDriver(TextWriter writer, TextReader reader)
    {
        _writer = writer;
        _reader = reader;
    }

    public (int Width, int Height) GetDisplaySize()
    {
        try
        {
            return (Console.WindowWidth, Console.WindowHeight);
        }
        catch
        {
            // Fallback if terminal size cannot be determined
            return (80, 24);
        }
    }

    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        Console.OutputEncoding = Encoding.UTF8;

        var sb = new StringBuilder();
        sb.Append(AnsiCommands.HideCursor); // Hide cursor
        sb.Append(AnsiCommands.ClearScreen);   // Clear screen
        sb.Append(AnsiCommands.MoveCursorHome);    // Move cursor to home position

        await _writer.WriteAsync(sb.ToString().AsMemory(), cancellationToken);
        await _writer.FlushAsync(cancellationToken);
        _initialized = true;
    }

    public async ValueTask RenderAsync(CellBuffer buffer, CancellationToken cancellationToken = default)
    {
        if (!_initialized)
        {
            await InitializeAsync(cancellationToken);
        }

        var sb = new StringBuilder(capacity: Math.Max(256, buffer.Width * buffer.Height * 2));

        var canDiff = _lastFrame is not null && _lastWidth == buffer.Width && _lastHeight == buffer.Height;

        if (!canDiff)
        {
            // Full render: clear and redraw everything.
            sb.Append(AnsiCommands.Reset);
            sb.Append(AnsiCommands.ClearScreen);
            sb.Append(AnsiCommands.MoveCursorHome);

            _lastFrame = new Cell[buffer.Width, buffer.Height];
            _lastWidth = buffer.Width;
            _lastHeight = buffer.Height;
        }

        RgbaColor? currentBg = null;
        RgbaColor? currentFg = null;
        var currentStyle = TextStyle.None;

        for (var row = 0; row < buffer.Height; row++)
        {
            for (var col = 0; col < buffer.Width; col++)
            {
                var cell = buffer[col, row];

                // Optional legacy sentinel: treat as unchanged.
                if (cell.IsNoChange)
                    continue;

                if (canDiff)
                {
                    var prev = _lastFrame![col, row];
                    if (CellsEqual(prev, cell))
                        continue;
                }

                sb.Append(AnsiCommands.MoveCursor(row + 1, col + 1));

                if (!Equals(cell.Foreground, currentFg) ||
                    !Equals(cell.Background, currentBg) ||
                    cell.Style != currentStyle)
                {
                    AppendSgrForCell(sb, cell, ref currentFg, ref currentBg, ref currentStyle);
                }

                sb.Append(cell.Rune.ToString());

                if (_lastFrame is not null)
                {
                    _lastFrame[col, row] = cell;
                }
            }
        }

        sb.Append(AnsiCommands.Reset);

        await _writer.WriteAsync(sb.ToString().AsMemory(), cancellationToken);
        await _writer.FlushAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_initialized)
        {
            return;
        }

        var sb = new StringBuilder();
        sb.Append(AnsiCommands.Reset);
        sb.Append(AnsiCommands.ClearScreen);
        sb.Append(AnsiCommands.MoveCursorHome);
        sb.Append(AnsiCommands.ShowCursor);

        await _writer.WriteAsync(sb.ToString().AsMemory());
        await _writer.FlushAsync();

        _lastFrame = null;
        _lastWidth = 0;
        _lastHeight = 0;
    }

    private static void AppendSgrForCell(
        StringBuilder sb,
        Cell cell,
        ref RgbaColor? currentFg,
        ref RgbaColor? currentBg,
        ref TextStyle currentStyle)
    {
        // full reset and reapply everything
        // (can optimise later by computing minimal changes).
        sb.Append(AnsiCommands.Reset);

        var codes = new List<string>();

        // Text style
        if (cell.Style.HasFlag(TextStyle.Bold))
            codes.Add("1");
        if (cell.Style.HasFlag(TextStyle.Italic))
            codes.Add("3");
        if (cell.Style.HasFlag(TextStyle.Underline))
            codes.Add("4");
        if (cell.Style.HasFlag(TextStyle.Inverse))
            codes.Add("7");

        static bool IsTransparent(RgbaColor? c) => !c.HasValue || c.Value.A == 0;

        // Foreground
        if (IsTransparent(cell.Foreground))
        {
            codes.Add("39"); // default FG
        }
        else
        {
            var fg = cell.Foreground!.Value;
            codes.Add($"38;2;{fg.R};{fg.G};{fg.B}");
        }

        // Background
        if (IsTransparent(cell.Background))
        {
            codes.Add("49"); // default BG
        }
        else
        {
            var bg = cell.Background!.Value;
            codes.Add($"48;2;{bg.R};{bg.G};{bg.B}");
        }

        if (codes.Count > 0)
        {
            sb.Append("\u001b[");
            sb.Append(string.Join(";", codes));
            sb.Append('m');
        }

        currentFg = cell.Foreground;
        currentBg = cell.Background;
        currentStyle = cell.Style;
    }

    private static bool Equals(RgbaColor? a, RgbaColor? b)
    {
        if (!a.HasValue && !b.HasValue)
            return true;
        if (a.HasValue != b.HasValue)
            return false;
        var x = a!.Value;
        var y = b!.Value;
        return x.R == y.R && x.G == y.G && x.B == y.B && x.A == y.A;
    }

    private static bool CellsEqual(Cell a, Cell b)
    {
        return a.Rune.Value == b.Rune.Value &&
               Equals(a.Foreground, b.Foreground) &&
               Equals(a.Background, b.Background) &&
               a.Style == b.Style;
    }
}
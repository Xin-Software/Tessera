using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Drivers.AnsiTerminal;

namespace Tessera.Examples.Browser;

internal sealed class BrowserWindow(Browser browser, AnsiTerminalDriver display, CancellationTokenSource stop) : IInputEventSink
{
    private static readonly RgbaColor Chrome = new(47, 60, 76);
    private static readonly RgbaColor Ink = new(242, 246, 251);
    private const string Shortcuts = "F2 Open  Tab Focus  Enter Activate  PgUp/Dn Scroll  F7/F8 History  F5 Reload  Esc";
    private string? _entry;
    private CellBuffer? _pageFrame;
    private int _width, _height;

    public async ValueTask EnqueueAsync(ResizeEvent size, CancellationToken token)
    {
        _width = size.Width > 0 ? size.Width : 80;
        _height = size.Height > 0 ? size.Height : 24;
        _pageFrame = null;
        browser.Resize(_width, Math.Max(1, _height - 2));
        await PaintAsync(token);
    }

    public async ValueTask EnqueueAsync(KeyPressEvent key, CancellationToken token)
    {
        if (key.Key == ConsoleKey.F2 || (key.Key == ConsoleKey.L && key.Modifiers.HasFlag(ConsoleModifiers.Control)))
            _entry = "";
        else if (_entry is not null)
        {
            switch (key.Key)
            {
                case ConsoleKey.Escape: _entry = null; break;
                case ConsoleKey.Enter:
                    var address = _entry;
                    _entry = null;
                    await browser.OpenAsync(address, token);
                    break;
                case ConsoleKey.Backspace when _entry.Length > 0:
                    _entry = _entry[..^1];
                    break;
                default:
                    if (!char.IsControl(key.Char)) _entry += key.Char;
                    break;
            }
        }
        else if (key.Key == ConsoleKey.F5)
            await browser.TravelAsync(0, token);
        else if (key.Key == ConsoleKey.F7 || (key.Key == ConsoleKey.LeftArrow && key.Modifiers.HasFlag(ConsoleModifiers.Alt)))
            await browser.TravelAsync(-1, token);
        else if (key.Key == ConsoleKey.F8 || (key.Key == ConsoleKey.RightArrow && key.Modifiers.HasFlag(ConsoleModifiers.Alt)))
            await browser.TravelAsync(1, token);
        else if (!await browser.HandleKeyAsync(key, token) && key.Key == ConsoleKey.Escape)
        {
            stop.Cancel();
            return;
        }
        await PaintAsync(token);
    }

    public ValueTask PaintAnimationAsync(CancellationToken token) =>
        _height > 2 && browser.AnimationFrameDue ? PaintAsync(token) : ValueTask.CompletedTask;

    private ValueTask PaintAsync(CancellationToken token)
    {
        var frame = new CellBuffer(_width, _height);
        if (_height > 2)
        {
            if (_entry is null || _pageFrame is null || browser.AnimationFrameDue) _pageFrame = browser.Render(token);
            if (_pageFrame is not null) frame.Blit(_pageFrame, 0, 1);
        }

        string address = browser.Address?.AbsoluteUri ?? "";
        if (_entry is not null)
        {
            int visible = Math.Max(0, _width - 7);
            address = "Open> " + _entry[Math.Max(0, _entry.Length - visible)..] + "▏";
        }
        frame.FillBackground(0, 0, _width, 1, Chrome);
        frame.Write(0, 0, address, Ink, Chrome, TextStyle.Bold);
        if (_height > 1)
        {
            frame.FillBackground(0, _height - 1, _width, 1, Chrome);
            string status = _entry is null ? browser.Status ?? browser.FocusedLink ?? Shortcuts : "Enter Open   Esc Cancel";
            frame.Write(0, _height - 1, status, Ink, Chrome);
        }
        return display.RenderAsync(frame, token);
    }

    public ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken token)
    {
        stop.Cancel();
        return ValueTask.CompletedTask;
    }

    public ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
    public ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
}

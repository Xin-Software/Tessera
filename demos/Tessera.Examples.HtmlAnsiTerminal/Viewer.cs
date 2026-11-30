using System.Threading.Channels;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Drivers.AnsiTerminal;
using Tessera.Html;

internal sealed class Viewer(HtmlTerminalSession session, AnsiTerminalDriver display) : IInputEventSink
{
    private readonly Channel<IInputEvent> _events = Channel.CreateUnbounded<IInputEvent>(
        new UnboundedChannelOptions { SingleReader = true });
    private int _redrawQueued;

    public async Task RunAsync(AnsiInputDriver input, CancellationToken token)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        session.Invalidated += RequestFrame;
        var pump = PumpAsync(input, stop.Token);
        try
        {
            RequestFrame();
            while (await _events.Reader.WaitToReadAsync(stop.Token))
            {
                bool redraw = false;
                while (_events.Reader.TryRead(out var ev))
                {
                    switch (ev)
                    {
                        case ResizeEvent size:
                            session.Resize(size.Width > 0 ? size.Width : 80, size.Height > 0 ? size.Height : 24);
                            break;
                        case KeyPressEvent key:
                            if (!session.HandleKey(key) && key.Key is ConsoleKey.Q or ConsoleKey.Escape)
                                return;
                            break;
                        case RequestStopEvent:
                            return;
                        case CustomInputEvent:
                            Interlocked.Exchange(ref _redrawQueued, 0);
                            redraw = true;
                            break;
                    }
                }
                if (redraw) await display.RenderAsync(session.Render(stop.Token), stop.Token);
            }
        }
        finally
        {
            session.Invalidated -= RequestFrame;
            stop.Cancel();
            await pump;
        }
    }

    private async Task PumpAsync(AnsiInputDriver input, CancellationToken token)
    {
        try
        {
            await input.RunAsync(this, token, _ =>
            {
                if (session.AnimationFrameDue) RequestFrame();
                return ValueTask.CompletedTask;
            });
        }
        finally { _events.Writer.TryComplete(); }
    }

    private void RequestFrame()
    {
        if (Interlocked.Exchange(ref _redrawQueued, 1) == 0)
            _events.Writer.TryWrite(new CustomInputEvent(null));
    }

    public ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken token) => _events.Writer.WriteAsync(ev, token);
    public ValueTask EnqueueAsync(KeyPressEvent ev, CancellationToken token) => _events.Writer.WriteAsync(ev, token);
    public ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken token) => _events.Writer.WriteAsync(ev, token);
    public ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
    public ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken token) => _events.Writer.WriteAsync(ev, token);
}

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Drivers.AnsiTerminal;

namespace Tessera.Blazor;

public static class TesseraApp
{
    /// <summary>Run a root Razor component in the current terminal until Escape, Ctrl+C or cancellation.</summary>
    public static async Task RunAsync<T>(Action<IServiceCollection>? configureServices = null,
        CancellationToken cancellationToken = default) where T : IComponent
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new InvalidOperationException("Run in an interactive terminal, or use TesseraBlazorSession to render a cell buffer.");
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; stop.Cancel(); };
        Console.CancelKeyPress += cancel;
        try
        {
            await using var display = new AnsiTerminalDriver();
            await using var input = new AnsiInputDriver();
            var (width, height) = display.GetDisplaySize();
            await using var session = await TesseraBlazorSession.OpenAsync<T>(
                width > 0 ? width : 80, height > 0 ? height : 24, configureServices, cancellationToken: stop.Token);
            await display.RenderAsync(await session.RenderAsync(stop.Token), stop.Token);
            await input.RunAsync(new TerminalInput(session, stop), stop.Token, async token =>
            {
                if (await session.RenderIfDueAsync(token) is { } frame)
                    await display.RenderAsync(frame, token);
            });
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally { Console.CancelKeyPress -= cancel; }
    }

    private sealed class TerminalInput(TesseraBlazorSession session, CancellationTokenSource stop) : IInputEventSink
    {
        public async ValueTask EnqueueAsync(KeyPressEvent ev, CancellationToken token)
        {
            if (!await session.HandleKeyAsync(ev) && ev.Key == ConsoleKey.Escape) stop.Cancel();
        }

        public ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken token) =>
            new(session.ResizeAsync(ev.Width > 0 ? ev.Width : 80, ev.Height > 0 ? ev.Height : 24));
        public ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken token)
        {
            stop.Cancel();
            return ValueTask.CompletedTask;
        }
        public ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
        public ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
    }
}

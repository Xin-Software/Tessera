using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Tessera.Blazor;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Drivers.AnsiTerminal;

namespace Tessera.Desktui;

public static class DesktopHost
{
    public static async Task RunAsync(string directory, IEnumerable<DesktopApp> apps,
        Action<IServiceCollection>? configureServices = null)
    {
        using var stop = new CancellationTokenSource();
        void Stop(PosixSignalContext signal) { signal.Cancel = true; stop.Cancel(); }
        using var hangup = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGHUP, Stop);
        using var terminate = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);
        await using var desk = new Desktop(directory, apps);
        await using var display = new AnsiTerminalDriver();
        await using var input = new AnsiInputDriver();
        var (width, height) = display.GetDisplaySize();
        desk.Resize(width > 0 ? width : 80, height > 0 ? height : 24);
        await using var session = await TesseraBlazorSession.OpenAsync<DesktopShell>(desk.Width, desk.Height,
            services =>
            {
                services.AddSingleton(desk);
                configureServices?.Invoke(services);
            });
        var host = new DesktopInput(desk, session, stop);
        desk.QuitRequested += stop.Cancel;
        bool previous = Console.TreatControlCAsInput;
        try
        {
            Console.TreatControlCAsInput = true;
            await input.RunAsync(host, stop.Token, async token =>
            {
                await desk.UpdateAsync(token);
                if (await session.RenderIfDueAsync(token) is { } frame)
                    await display.RenderAsync(frame, token);
            });
        }
        finally { Console.TreatControlCAsInput = previous; }
    }
}

internal sealed class DesktopInput(Desktop desk, TesseraBlazorSession session, CancellationTokenSource stop) : IInputEventSink
{
    public async ValueTask EnqueueAsync(KeyPressEvent key, CancellationToken token)
    {
        if (await desk.HandleKeyAsync(key, token)) return;
        if (!await session.HandleKeyAsync(key) && key.Key == ConsoleKey.Escape) desk.RequestQuit();
    }

    public async ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken token)
    {
        desk.Resize(ev.Width > 0 ? ev.Width : 80, ev.Height > 0 ? ev.Height : 24);
        await session.ResizeAsync(desk.Width, desk.Height);
    }

    public ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken token) { stop.Cancel(); return ValueTask.CompletedTask; }
    public ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
    public ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken token) => ValueTask.CompletedTask;
}

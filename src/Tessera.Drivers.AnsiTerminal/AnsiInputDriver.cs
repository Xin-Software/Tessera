using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Drivers.Abstractions;

namespace Tessera.Drivers.AnsiTerminal;

public sealed class AnsiInputDriver : IInputDriver, IAsyncDisposable
{
    private readonly TimeSpan _pollInterval;
    private bool _running;
    private bool _disposed;
    //private bool _originalTreatControlCAsInput;

    public AnsiInputDriver(TimeSpan? pollInterval = null)
        => _pollInterval = pollInterval ?? TimeSpan.FromMilliseconds(15);

    public ValueTask RunAsync(IInputEventSink sink, CancellationToken cancellationToken = default)
        => RunAsync(sink, cancellationToken, null);

    /// <summary>Poll input and give the host a serialized opportunity to present a timed frame.</summary>
    public async ValueTask RunAsync(IInputEventSink sink, CancellationToken cancellationToken, Func<CancellationToken, ValueTask>? onIdle)
    {
        ArgumentNullException.ThrowIfNull(sink);

        if (_running)
            throw new InvalidOperationException("AnsiInputDriver is already running.");

        if (Console.IsInputRedirected)
            throw new InvalidOperationException("Console input is redirected; cannot read keys interactively.");

        _running = true;

        // This just sucks
        //_originalTreatControlCAsInput = Console.TreatControlCAsInput;
        //Console.TreatControlCAsInput = true;

        ConsoleCancelEventHandler? cancelHandler = (_, e) =>
        {
            // Prevent process termination on Ctrl+C so your loop can treat it as input (where supported).
            e.Cancel = true;
        };
        Console.CancelKeyPress += cancelHandler;

        try
        {
            var (lastWidth, lastHeight) = GetTerminalSize();
            await sink.EnqueueAsync(new ResizeEvent(lastWidth, lastHeight), cancellationToken).ConfigureAwait(false);
            while (!cancellationToken.IsCancellationRequested)
            {
                // Drain available keys
                while (Console.KeyAvailable)
                {
                    var keyInfo = Console.ReadKey(intercept: true);
                    var ev = new KeyPressEvent(keyInfo.Key, keyInfo.KeyChar, keyInfo.Modifiers);
                    await sink.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
                }

                // Poll resize
                var (width, height) = GetTerminalSize();
                if (width != lastWidth || height != lastHeight)
                {
                    lastWidth = width;
                    lastHeight = height;
                    await sink.EnqueueAsync(new ResizeEvent(width, height), cancellationToken).ConfigureAwait(false);
                }

                if (onIdle is not null && !cancellationToken.IsCancellationRequested)
                    await onIdle(cancellationToken).ConfigureAwait(false);
                await Task.Delay(_pollInterval, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // expected
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
            RestoreConsole();
            _running = false;
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed) return ValueTask.CompletedTask;
        RestoreConsole();
        _disposed = true;
        return ValueTask.CompletedTask;
    }

    private static (int Width, int Height) GetTerminalSize()
    {
        try { return (Console.WindowWidth, Console.WindowHeight); }
        catch { return (80, 24); }
    }

    private void RestoreConsole()
    {
        if (_disposed) return;
        //Console.TreatControlCAsInput = _originalTreatControlCAsInput;
    }
}


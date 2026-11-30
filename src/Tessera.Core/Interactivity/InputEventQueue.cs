using System.Threading.Channels;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Nodes;

namespace Tessera.Core.Interactivity;

/// <summary>
/// A bounded, non-blocking queue of input events produced by input drivers.
///
/// This type is deliberately queue-only: it does not own a dispatcher or a pump.
/// The frame/pipeline is expected to drain the queue deterministically.
/// </summary>
public sealed class InputEventQueue : IAsyncDisposable
    , IInputEventSink
    , IInputEventSource
{
    private readonly Channel<QueuedEvent> _channel;

    public InputEventQueue(InputEventQueueOptions? options = null)
    {
        var opts = options ?? new InputEventQueueOptions();

        _channel = Channel.CreateBounded<QueuedEvent>(new BoundedChannelOptions(opts.Capacity)
        {
            FullMode = opts.FullMode,
            SingleReader = opts.SingleReader,
            SingleWriter = opts.SingleWriter
        });
    }

    public async ValueTask EnqueueAsync(KeyPressEvent ev, CancellationToken cancellationToken = default)
    {
		await _channel.Writer.WriteAsync(new QueuedEvent(ev), cancellationToken).ConfigureAwait(false);
	}

    public async ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken cancellationToken = default)
    {
		await _channel.Writer.WriteAsync(new QueuedEvent(ev), cancellationToken).ConfigureAwait(false);
	}

    public async ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken cancellationToken = default)
    {
		await _channel.Writer.WriteAsync(new QueuedEvent(ev), cancellationToken).ConfigureAwait(false);
	}

    public async ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken cancellationToken = default)
    {
		await _channel.Writer.WriteAsync(new QueuedEvent(ev), cancellationToken).ConfigureAwait(false);
	}

    public async ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken cancellationToken = default)
    {
		await _channel.Writer.WriteAsync(new QueuedEvent(ev), cancellationToken).ConfigureAwait(false);
	}

    /// <summary>
    /// Try to dequeue a queued event without blocking.
    /// </summary>
    public bool TryDequeue(out QueuedEvent queuedEvent)
    {
		if (!_channel.Reader.TryRead(out queuedEvent))
			return false;
		return true;
	}

    /// <summary>
    /// Await until at least one item is available to read.
    /// Intended for outer control flow (e.g. event-driven waiting), not for pipeline stages.
    /// </summary>
    public ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.WaitToReadAsync(cancellationToken);

    /// <summary>
    /// Completes the queue, preventing further writes.
    /// </summary>
    public void Complete(Exception? error = null)
        => _channel.Writer.TryComplete(error);

    public ValueTask DisposeAsync()
    {
        Complete();
        return ValueTask.CompletedTask;
    }
}

public sealed record InputEventQueueOptions
{
    public int Capacity { get; init; } = 256;
    public BoundedChannelFullMode FullMode { get; init; } = BoundedChannelFullMode.Wait;

    /// <summary>
    /// Set to true when only a single thread will drain the queue.
    /// </summary>
    public bool SingleReader { get; init; } = true;

    /// <summary>
    /// Set to true when only a single thread will enqueue events.
    /// </summary>
    public bool SingleWriter { get; init; }
}

/// <summary>
/// A queued input event with a cached dispatch function so it can be dispatched without knowing its generic type.
/// </summary>
public readonly struct QueuedEvent
{
    private readonly QueuedEventKind _kind;
    private readonly KeyPressEvent _keyPress;
    private readonly ResizeEvent _resize;
    private readonly MouseInputEvent _mouse;
    private readonly RequestStopEvent _requestStop;
    private readonly CustomInputEvent _custom;

    public QueuedEventKind Kind => _kind;

    public QueuedEvent(KeyPressEvent ev)
        : this()
    {
        _kind = QueuedEventKind.KeyPress;
        _keyPress = ev;
    }

    public QueuedEvent(ResizeEvent ev)
        : this()
    {
        _kind = QueuedEventKind.Resize;
        _resize = ev;
    }

    public QueuedEvent(MouseInputEvent ev)
        : this()
    {
        _kind = QueuedEventKind.MouseInput;
        _mouse = ev;
    }

    public QueuedEvent(RequestStopEvent ev)
        : this()
    {
        _kind = QueuedEventKind.RequestStop;
        _requestStop = ev;
    }

    public QueuedEvent(CustomInputEvent ev)
        : this()
    {
        _kind = QueuedEventKind.Custom;
        _custom = ev;
    }

    public ValueTask DispatchAsync(EventDispatcher dispatcher, Node root, CancellationToken cancellationToken = default)
    {
        return _kind switch
        {
            QueuedEventKind.KeyPress => dispatcher.DispatchAsync(_keyPress, root, cancellationToken),
            QueuedEventKind.Resize => dispatcher.DispatchAsync(_resize, root, cancellationToken),
            QueuedEventKind.MouseInput => dispatcher.DispatchAsync(_mouse, root, cancellationToken),
            QueuedEventKind.RequestStop => dispatcher.DispatchAsync(_requestStop, root, cancellationToken),
            QueuedEventKind.Custom => dispatcher.DispatchAsync(_custom, root, cancellationToken),
            _ => ValueTask.CompletedTask
        };
    }
}

public enum QueuedEventKind
{
    KeyPress,
    Resize,
    MouseInput,
    RequestStop,
    Custom
}

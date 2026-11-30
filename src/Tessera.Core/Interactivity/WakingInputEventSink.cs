using Tessera.Core.Interactivity.Events;
using Tessera.Core.Scheduling;

namespace Tessera.Core.Interactivity;

/// <summary>
/// Wraps an <see cref="IInputEventSink"/> and wakes a frame loop after enqueuing.
/// The frame loop is responsible for coalescing wakes via its internal signal.
/// </summary>
public sealed class WakingInputEventSink : IInputEventSink
{
	private readonly IInputEventSink _inner;
	private readonly IFrameWakeSink _wake;

	public WakingInputEventSink(IInputEventSink inner, IFrameWakeSink wake)
	{
		_inner = inner ?? throw new ArgumentNullException(nameof(inner));
		_wake = wake ?? throw new ArgumentNullException(nameof(wake));
	}

	public async ValueTask EnqueueAsync(KeyPressEvent ev, CancellationToken cancellationToken = default)
	{
		await _inner.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
		_wake.Wake();
	}

	public async ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken cancellationToken = default)
	{
		await _inner.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
		_wake.Wake();
	}

	public async ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken cancellationToken = default)
	{
		await _inner.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
		_wake.Wake();
	}

	public async ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken cancellationToken = default)
	{
		await _inner.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
		_wake.Wake();
	}

	public async ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken cancellationToken = default)
	{
		await _inner.EnqueueAsync(ev, cancellationToken).ConfigureAwait(false);
		_wake.Wake();
	}
}

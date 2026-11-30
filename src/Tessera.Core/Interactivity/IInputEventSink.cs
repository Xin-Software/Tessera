using Tessera.Core.Interactivity.Events;

namespace Tessera.Core.Interactivity;

/// <summary>
/// Narrow surface for producing input events.
/// Intentionally does not expose dequeue/drain operations.
/// </summary>
public interface IInputEventSink
{
	ValueTask EnqueueAsync(KeyPressEvent ev, CancellationToken cancellationToken = default);
	ValueTask EnqueueAsync(ResizeEvent ev, CancellationToken cancellationToken = default);
	ValueTask EnqueueAsync(MouseInputEvent ev, CancellationToken cancellationToken = default);
	ValueTask EnqueueAsync(RequestStopEvent ev, CancellationToken cancellationToken = default);
	ValueTask EnqueueAsync(CustomInputEvent ev, CancellationToken cancellationToken = default);
}

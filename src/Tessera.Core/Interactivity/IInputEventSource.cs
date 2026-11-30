namespace Tessera.Core.Interactivity;

/// <summary>
/// Narrow surface for consuming input events.
/// Intentionally does not expose enqueue operations.
/// </summary>
public interface IInputEventSource
{
	bool TryDequeue(out QueuedEvent queuedEvent);
	//int DrainTo(Span<QueuedEvent> destination);
	ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default);
}

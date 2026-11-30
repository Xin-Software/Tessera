using Tessera.Core.Interactivity;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class InputStage
{
	private readonly IInputEventSource _queue;
	private readonly EventDispatcher _dispatcher;

	public InputStage(IInputEventSource queue, EventDispatcher dispatcher)
	{
		_queue = queue ?? throw new ArgumentNullException(nameof(queue));
		_dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
	}

	public async ValueTask<InputStageResult> ProcessAsync(PipelineState state, CancellationToken cancellationToken = default)
	{
		var processed = 0;

		while (_queue.TryDequeue(out var ev))
		{
			processed++;

			if (ev.Kind == QueuedEventKind.RequestStop)
				state.StopRequested = true;

			await ev.DispatchAsync(_dispatcher, state.Root, cancellationToken).ConfigureAwait(false);
		}

		return new InputStageResult(processed);
	}
}

public readonly record struct InputStageResult(int EventsProcessed);

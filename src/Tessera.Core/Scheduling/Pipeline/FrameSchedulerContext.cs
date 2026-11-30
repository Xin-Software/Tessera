namespace Tessera.Core.Scheduling.Pipeline;

public readonly record struct FrameSchedulerContext(
	FrameLoopContext Frame,
	bool StopRequested,
	bool WantsContinuous,
	int InputEventsProcessed,
	DirtyFlags EffectsPlanned,
	bool DidRender,
	bool DidPresent,
	bool SizeChanged);

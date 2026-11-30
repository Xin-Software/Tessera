namespace Tessera.Core.Scheduling;

public readonly record struct FrameLoopContext(
    FrameTime Time,
    FrameWakeReason WakeReason,
	IFrameWakeSink Control);

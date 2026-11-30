namespace Tessera.Core.Scheduling.Pipeline;

/// <summary>
/// Pure scheduling policy that maps frame outcomes to a <see cref="FrameLoopDecision"/>.
/// </summary>
public sealed class FrameScheduler
{
	public FrameLoopDecision Decide(in FrameSchedulerContext ctx)
	{
		if (ctx.StopRequested)
			return FrameLoopDecision.Stop();

		// Explicitly manage continuous mode.
		var decision = FrameLoopDecision.SetContinuous(ctx.WantsContinuous);

		// If any input was processed, request another wake. This improves responsiveness in EventDriven mode.
		if (ctx.InputEventsProcessed > 0)
			decision = decision.WithWake(true);

		return decision;
	}
}

namespace Tessera.Core.Scheduling.Pipeline;

public interface IFramePipeline
{
	ValueTask<FrameLoopDecision> ExecuteAsync(FrameLoopContext ctx, CancellationToken cancellationToken = default);
}

using Tessera.Core.Geometry;
using Tessera.Core.Scheduling.Invalidation;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class InvalidationStage
{
	private readonly InvalidationService _invalidation;

	public InvalidationStage(InvalidationService invalidation)
	{
		_invalidation = invalidation ?? throw new ArgumentNullException(nameof(invalidation));
	}

	public InvalidationSnapshot Drain(PipelineState state)
		=> _invalidation.Drain(state.Root, state.Diagnostics);

	internal (DirtyFlags Effects, Optional<Rectangle> DirtyRegion) DrainEffects(PipelineState state)
		=> _invalidation.DrainEffects(state.Root, state.Diagnostics);
}

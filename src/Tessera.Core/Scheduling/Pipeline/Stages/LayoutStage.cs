using Tessera.Core.Layout;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class LayoutStage
{
	private readonly LayoutEngine _layoutEngine;
	private LayoutContext _layoutContext;

	public LayoutStage(LayoutEngine layoutEngine, LayoutContext layoutContext)
	{
		_layoutEngine = layoutEngine ?? throw new ArgumentNullException(nameof(layoutEngine));
		_layoutContext = layoutContext;
	}

	public void Execute(PipelineState state)
	{
		// Minimal, safe default: arrange entire subtree from root.
		_layoutEngine.ArrangeSubtree(in _layoutContext, state.Root, state.Viewport);
	}
}

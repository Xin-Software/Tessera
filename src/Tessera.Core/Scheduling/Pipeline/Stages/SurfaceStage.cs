using Tessera.Core.Geometry;
using Tessera.Core.Presentation;
using Tessera.Core.Surface;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class SurfaceStage
{
	private readonly IFramePresenter _presenter;

	public SurfaceStage(IFramePresenter presenter)
	{
		_presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
	}

	public SurfaceStageResult Execute(PipelineState state)
	{
		var (w, h) = _presenter.GetDisplaySize();
		w = Math.Max(1, w);
		h = Math.Max(1, h);

		var old = state.Viewport;
		var viewport = new Rectangle(0, 0, w, h);
		var sizeChanged = old.Width != viewport.Width || old.Height != viewport.Height;
		state.Viewport = viewport;

		if (state.Buffer is null || state.Buffer.Width != w || state.Buffer.Height != h)
		{
			state.Buffer = new CellBuffer(w, h);
			sizeChanged = true;
		}

		return new SurfaceStageResult(sizeChanged);
	}
}

public readonly record struct SurfaceStageResult(bool SizeChanged);

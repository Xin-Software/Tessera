using Tessera.Core.Presentation;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class PresentStage
{
	private readonly IFramePresenter _presenter;

	public PresentStage(IFramePresenter presenter)
	{
		_presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
	}

	public ValueTask ExecuteAsync(PipelineState state, CancellationToken cancellationToken = default)
	{
		if (state.Buffer is null)
			throw new InvalidOperationException("SurfaceStage must run before PresentStage.");

		return _presenter.PresentAsync(state.Buffer, cancellationToken);
	}
}

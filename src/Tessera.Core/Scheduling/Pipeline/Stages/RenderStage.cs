using Tessera.Core.Geometry;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Values;

namespace Tessera.Core.Scheduling.Pipeline.Stages;

public sealed class RenderStage
{
	private readonly SceneRenderEngine _sceneRenderer;
	private readonly IUnitConverter _unitConverter;
	private readonly IPropertyResolver _propertyResolver;

	public RenderStage(SceneRenderEngine sceneRenderer, IUnitConverter unitConverter, IPropertyResolver propertyResolver)
	{
		_sceneRenderer = sceneRenderer ?? throw new ArgumentNullException(nameof(sceneRenderer));
		_unitConverter = unitConverter ?? throw new ArgumentNullException(nameof(unitConverter));
		_propertyResolver = propertyResolver ?? throw new ArgumentNullException(nameof(propertyResolver));
	}

	public ValueTask<bool> ExecuteAsync(PipelineState state, CancellationToken cancellationToken = default)
	{
		if (state.Buffer is null)
			throw new InvalidOperationException("SurfaceStage must run before RenderStage.");

		if (!state.ForceFull && !state.Clip.HasValue)
			return ValueTask.FromResult(false);

		var viewport = state.Viewport;
		var clip = state.ForceFull ? viewport : state.Clip.Value.GetIntersection(viewport);
		if (clip.Width <= 0 || clip.Height <= 0)
			return ValueTask.FromResult(false);

		var ctx = new RenderContext(
			Viewport: viewport,
			Clip: viewport,
			UnitConverter: _unitConverter,
			PropertyResolver: _propertyResolver);

		var useRegion = clip != viewport;
		var overlay = useRegion
			? _sceneRenderer.RenderRegion(state.Scene, in ctx, clip)
			: _sceneRenderer.Render(state.Scene, in ctx);

		if (state.ForceFull)
			state.Buffer.Clear();
		else
			state.Buffer.ClearRegion(clip);

		state.Buffer.Blit(overlay, destX: useRegion ? clip.X : 0, destY: useRegion ? clip.Y : 0);
		return ValueTask.FromResult(true);
	}
}

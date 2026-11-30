using Tessera.Core.Geometry;
using Tessera.Core.Interactivity;
using Tessera.Core.Presentation;
using Tessera.Core.Rendering;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline.Stages;

namespace Tessera.Core.Scheduling.Pipeline;

/// <summary>
/// Frame orchestrator that runs pipeline stages in a deterministic order.
/// This is the only object that <see cref="FrameLoop"/> needs to call.
/// </summary>
public sealed class FramePipeline
	: IFramePipeline
{
	private readonly PipelineState _state;
	private readonly FrameScheduler _scheduler;
	private readonly InvalidationService _invalidationService;

	private readonly SurfaceStage _surface;
	private readonly InvalidationStage _invalidation;
	private readonly InputStage _input;
	private readonly UpdateStage _update;
	private readonly LayoutStage _layout;
	private readonly RenderStage _render;
	private readonly PresentStage _present;

	private bool _firstFrame = true;

	public FramePipeline(
		PipelineState state,
		FrameScheduler scheduler,
		IFramePresenter presenter,
		IInputEventSource input,
		EventDispatcher dispatcher,
		InvalidationService invalidation,
		UpdateStage update,
		LayoutStage layout,
		RenderStage render,
		PresentStage present)
	{
		_state = state ?? throw new ArgumentNullException(nameof(state));
		_scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
		_invalidationService = invalidation ?? throw new ArgumentNullException(nameof(invalidation));

		_surface = new SurfaceStage(presenter ?? throw new ArgumentNullException(nameof(presenter)));
		_invalidation = new InvalidationStage(_invalidationService);
		_input = new InputStage(
			input ?? throw new ArgumentNullException(nameof(input)),
			dispatcher ?? throw new ArgumentNullException(nameof(dispatcher)));
		_update = update ?? throw new ArgumentNullException(nameof(update));

		_layout = layout ?? throw new ArgumentNullException(nameof(layout));
		_render = render ?? throw new ArgumentNullException(nameof(render));
		_present = present ?? throw new ArgumentNullException(nameof(present));
	}

	public async ValueTask<FrameLoopDecision> ExecuteAsync(FrameLoopContext ctx, CancellationToken cancellationToken = default)
	{
		// 1) Force full work on first frame.
		_state.ForceFull = _firstFrame || ctx.WakeReason == FrameWakeReason.Initial;
		_state.WantsContinuous = false;
		_state.StopRequested = false;
		_state.Clip = Optional<Rectangle>.Unset;

		// 2) Surface/size stage (resize forces full).
		var surfaceResult = _surface.Execute(_state);
		if (surfaceResult.SizeChanged)
			_state.ForceFull = true;

		// 3) Invalidation drain (pre-input)
		var beforeInput = _invalidation.DrainEffects(_state);

		// 4) Input dispatch
		var inputResult = await _input.ProcessAsync(_state, cancellationToken).ConfigureAwait(false);

		// 5) Update (app/scene tick)
		await _update.ExecuteAsync(
			_state,
			new UpdateContext(
				Root: _state.Root,
				Viewport: _state.Viewport,
				Time: ctx.Time,
				Invalidation: _invalidationService,
				Diagnostics: _state.Diagnostics),
			cancellationToken).ConfigureAwait(false);

		// 6) Invalidation drain (post-input/update) to capture handler/update invalidations same-frame
		var afterUpdate = _invalidation.DrainEffects(_state);

		// 7) Merge invalidation effects and bounds.
		var effects = beforeInput.Effects | afterUpdate.Effects;
		var dirtyRegion = MergeDirtyRegions(beforeInput.DirtyRegion, afterUpdate.DirtyRegion);

		if (_state.ForceFull)
		{
			effects |= DirtyFlags.Layout | DirtyFlags.Full;
			// Layout implies render+present, but keep it explicit for readability.
			effects |= DirtyFlags.Render | DirtyFlags.Present;
		}

		// 8) Decide clip region.
		var viewport = _state.Viewport;
		if (_state.ForceFull || !dirtyRegion.HasValue)
		{
			_state.Clip = Optional<Rectangle>.From(viewport);
		}
		else
		{
			var clip = dirtyRegion.Value.GetIntersection(viewport);
			if (clip.Width > 0 && clip.Height > 0)
				_state.Clip = Optional<Rectangle>.From(clip);
			else
				_state.Clip = Optional<Rectangle>.Unset;
		}

		// 9) Run work stages.
		if ((effects & DirtyFlags.Layout) != 0)
		{
			_layout.Execute(_state);
		}

		var didRender = false;
		if ((effects & DirtyFlags.Render) != 0)
		{
			didRender = await _render.ExecuteAsync(_state, cancellationToken).ConfigureAwait(false);
		}

		var didPresent = false;
		if ((effects & DirtyFlags.Present) != 0)
		{
			// If we skipped render due to empty clip, there's nothing new to present.
			if (didRender)
			{
				await _present.ExecuteAsync(_state, cancellationToken).ConfigureAwait(false);
				didPresent = true;
			}
		}

		_firstFrame = false;

		// 10) FrameLoop decision (policy)
		var schedCtx = new FrameSchedulerContext(
			Frame: ctx,
			StopRequested: _state.StopRequested,
			WantsContinuous: _state.WantsContinuous,
			InputEventsProcessed: inputResult.EventsProcessed,
			EffectsPlanned: effects,
			DidRender: didRender,
			DidPresent: didPresent,
			SizeChanged: surfaceResult.SizeChanged);

		return _scheduler.Decide(in schedCtx);
	}

	private static Optional<Rectangle> MergeDirtyRegions(Optional<Rectangle> first, Optional<Rectangle> second)
	{
		if (first.HasValue && second.HasValue)
			return Optional<Rectangle>.From(first.Value.GetUnion(second.Value));

		return first.HasValue ? first : second;
	}
}

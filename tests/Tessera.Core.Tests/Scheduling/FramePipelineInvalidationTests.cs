using Tessera.Core.Geometry;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Nodes;
using Tessera.Core.Presentation;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Scheduling;

public sealed class FramePipelineInvalidationTests
{
    [Fact]
    public async Task RendersInvalidationsQueuedBeforeInputDuringInputAndDuringUpdateInTheSameFrame()
    {
        var tree = RenderTree.Create();
        tree.Root.SetLayoutElement(new FixedSizeElement(10, 4), LeafLayout.Instance);
        var beforeInput = AddMarker(tree.Root, 1);
        var duringInput = AddMarker(tree.Root, 3);
        var duringUpdate = AddMarker(tree.Root, 5);
        var outside = AddMarker(tree.Root, 8);

        var scene = new RenderScene();
        scene.Add(tree);
        var presenter = new RecordingPresenter();
        var state = new PipelineState(tree.Root, scene, diagnostics: null);
        await using var input = new InputEventQueue();
        var invalidation = new InvalidationService();
        var color = new RgbaColor(42, 70, 101);

        tree.Root.AddHandler(new MarkerHandler(duringInput, color, invalidation));
        var update = new MarkerUpdate(duringUpdate, color);
        var units = new UnitConverter([]);
        var properties = new PropertyResolver(AmbientPropertyContext.Empty);
        var layout = new LayoutEngine([new LeafLayoutAlgorithm()]);
        var pipeline = new FramePipeline(
            state,
            new FrameScheduler(),
            presenter,
            input,
            new EventDispatcher(new KeyFocusService()),
            invalidation,
            new UpdateStage([update]),
            new LayoutStage(layout, layout.CreateContext(units, properties)),
            new RenderStage(new SceneRenderEngine(new RenderTreeEngine()), units, properties),
            new PresentStage(presenter));

        var loop = new FrameLoop(new FrameLoopOptions());
        await pipeline.ExecuteAsync(new FrameLoopContext(default, FrameWakeReason.Initial, loop.Control));

        SetBackground(beforeInput, color);
        SetBackground(outside, color);
        invalidation.InvalidateRender(beforeInput);
        invalidation.InvalidatePresent(beforeInput);
        await input.EnqueueAsync(new CustomInputEvent(null, InputEventTarget.Root, Bubble: false));
        update.Enabled = true;
        await pipeline.ExecuteAsync(new FrameLoopContext(default, FrameWakeReason.Wake, loop.Control));

        Assert.Equal(2, presenter.FramesPresented);
        var buffer = Assert.IsType<CellBuffer>(presenter.LastFrame);
        Assert.Equal(color, buffer[1, 1].Background);
        Assert.Equal(color, buffer[3, 1].Background);
        Assert.Equal(color, buffer[5, 1].Background);
        Assert.Null(buffer[8, 1].Background);
    }

    private static Node AddMarker(Node root, int x)
    {
        var marker = root.AddRenderableChild();
        var bounds = new Rectangle(x, 1, 1, 1);
        marker.Set(new LayoutBoxComponent(bounds, bounds));
        return marker;
    }

    private static void SetBackground(Node marker, RgbaColor color)
        => marker.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(BackgroundColor: color)));

    private sealed class MarkerHandler(Node marker, RgbaColor color, InvalidationService invalidation)
        : IEventHandler<CustomInputEvent>
    {
        public ValueTask<EventResult> HandleEventAsync(CustomInputEvent ev, CancellationToken cancellationToken = default)
        {
            SetBackground(marker, color);
            invalidation.InvalidateRender(marker);
            return ValueTask.FromResult(EventResult.Continue);
        }
    }

    private sealed class MarkerUpdate(Node marker, RgbaColor color) : IUpdateSource
    {
        public bool Enabled { get; set; }

        public ValueTask<bool> UpdateAsync(UpdateContext context, CancellationToken cancellationToken = default)
        {
            if (Enabled)
            {
                SetBackground(marker, color);
                context.Invalidation.InvalidateRender(marker);
            }

            return ValueTask.FromResult(false);
        }
    }

    private sealed class RecordingPresenter : IFramePresenter
    {
        public int FramesPresented { get; private set; }
        public CellBuffer? LastFrame { get; private set; }

        public (int Width, int Height) GetDisplaySize() => (10, 4);

        public ValueTask PresentAsync(CellBuffer buffer, CancellationToken cancellationToken = default)
        {
            FramesPresented++;
            LastFrame = buffer;
            return ValueTask.CompletedTask;
        }
    }
}

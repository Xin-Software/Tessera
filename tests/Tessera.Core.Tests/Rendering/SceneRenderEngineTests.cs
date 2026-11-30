using Tessera.Core.Geometry;
using Tessera.Core.Interactivity;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Nodes;
using Tessera.Core.Presentation;
using Tessera.Core.Rendering;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Rendering;

public sealed class SceneRenderEngineTests
{
    private readonly UnitConverter _units = new([]);
    private readonly PropertyResolver _properties = new(AmbientPropertyContext.Empty);
    private readonly SceneRenderEngine _renderer = new(new RenderTreeEngine());

    [Theory]
    [InlineData(-2)]
    [InlineData(0)]
    [InlineData(2)]
    public async Task SingleTreeMatchesSceneComposition(int zIndex)
    {
        var viewport = new Rectangle(0, 0, 4, 2);
        var context = new RenderContext(viewport, viewport, _units, _properties);
        var tree = RenderTree.Create(zIndex);
        tree.Root.Set(new LayoutBoxComponent(viewport, viewport));
        tree.Root.Set(new NodeRenderComponent(new PaintGlyph("A", new RgbaColor(7, 8, 9, 0))));
        var child = tree.Root.AddRenderableChild();
        child.Set(new LayoutBoxComponent(viewport, viewport));
        child.Set(new ZIndexComponent(1));
        child.Set(new NodeRenderComponent(new PaintGlyph("B", new RgbaColor(1, 2, 3), x: 1)));

        var scene = new RenderScene();
        scene.Add(tree);
        var sync = _renderer.Render(scene, in context);
        var asyncBuffer = await _renderer.RenderAsync(scene, context);

        scene.Add(RenderTree.Create());
        var composed = _renderer.Render(scene, in context);

        Assert.Equal('A', (char)sync[0, 0].Rune.Value);
        Assert.Null(sync[0, 0].Foreground);
        Assert.Equal('B', (char)sync[1, 0].Rune.Value);
        Assert.Equal(viewport.Width, sync.Width);
        Assert.Equal(viewport.Height, sync.Height);
        for (var y = 0; y < viewport.Height; y++)
        for (var x = 0; x < viewport.Width; x++)
        {
            Assert.Equal(composed[x, y], sync[x, y]);
            Assert.Equal(composed[x, y], asyncBuffer[x, y]);
        }
    }

    [Fact]
    public async Task MultipleTreesUseSceneZOrderAndInsertionOrderForTies()
    {
        var viewport = new Rectangle(0, 0, 1, 1);
        var context = new RenderContext(viewport, viewport, _units, _properties);
        var scene = new RenderScene();
        scene.Add(Tree(1, "A"));
        scene.Add(Tree(1, "B"));
        scene.Add(Tree(0, "C"));

        Assert.Equal('B', (char)_renderer.Render(scene, in context)[0, 0].Rune.Value);
        Assert.Equal('B', (char)(await _renderer.RenderAsync(scene, context))[0, 0].Rune.Value);

        RenderTree Tree(int zIndex, string glyph)
        {
            var tree = RenderTree.Create(zIndex);
            tree.Root.Set(new LayoutBoxComponent(viewport, viewport));
            tree.Root.Set(new NodeRenderComponent(new PaintGlyph(glyph, null)));
            return tree;
        }
    }

    [Fact]
    public async Task ResizeForcesRedrawAfterTheInitialFrame()
    {
        var tree = RenderTree.Create();
        tree.Root.SetLayoutElement(new BoxElement(), LeafLayout.Instance);
        tree.Root.Set(new NodeRenderComponent(new PaintGlyph("A", null)));
        var scene = new RenderScene();
        scene.Add(tree);

        var presenter = new RecordingPresenter();
        await using var input = new InputEventQueue();
        var layout = new LayoutEngine([new LeafLayoutAlgorithm()]);
        var pipeline = new FramePipeline(
            new PipelineState(tree.Root, scene, diagnostics: null), new FrameScheduler(), presenter,
            input, new EventDispatcher(new KeyFocusService()), new InvalidationService(),
            new UpdateStage([]), new LayoutStage(layout, layout.CreateContext(_units, _properties)),
            new RenderStage(_renderer, _units, _properties), new PresentStage(presenter));

        var control = new FrameLoop(FrameLoopOptions.EventDriven()).Control;
        await pipeline.ExecuteAsync(new FrameLoopContext(default, FrameWakeReason.Initial, control));
        Assert.Equal('A', (char)presenter.Buffer![0, 0].Rune.Value);

        presenter.Width = 4;
        tree.Root.Set(new NodeRenderComponent(new PaintGlyph("B", null, x: 3)));
        await pipeline.ExecuteAsync(new FrameLoopContext(default, FrameWakeReason.Wake, control));

        Assert.Equal(4, presenter.Buffer!.Width);
        Assert.Equal(' ', (char)presenter.Buffer[0, 0].Rune.Value);
        Assert.Equal('B', (char)presenter.Buffer[3, 0].Rune.Value);
    }

    private sealed class PaintGlyph(string glyph, RgbaColor? color, int x = 0) : INodeRenderer
    {
        public void Render(in RenderContext context, Node node, in LayoutBoxComponent layoutBox, IRenderCommandSink sink)
            => sink.Write(x, 0, glyph, color, null);
    }

    private sealed class RecordingPresenter : IFramePresenter
    {
        public int Width { get; set; } = 2;
        public CellBuffer? Buffer { get; private set; }

        public (int Width, int Height) GetDisplaySize() => (Width, 1);

        public ValueTask PresentAsync(CellBuffer buffer, CancellationToken cancellationToken = default)
        {
            Buffer = buffer;
            return ValueTask.CompletedTask;
        }
    }
}

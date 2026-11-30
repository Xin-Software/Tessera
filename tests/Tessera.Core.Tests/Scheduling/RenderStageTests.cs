using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Scheduling;

public sealed class RenderStageTests
{
    private static readonly UnitConverter Units = new([]);
    private static readonly PropertyResolver Properties = new(AmbientPropertyContext.Empty);
    private static readonly RgbaColor Blue = new(0, 0, 255);
    private static readonly RgbaColor Red = new(255, 0, 0);

    [Fact]
    public async Task Dirty_redraw_preserves_wrapping_layers_transparency_and_exterior_cells()
    {
        var viewport = new Rectangle(0, 0, 40, 20);
        var dirtyRegion = new Rectangle(7, 3, 10, 4);
        var scene = new RenderScene();
        var background = AddTree(scene, viewport, z: -1);
        SetPaint(background.Root, background: Blue);
        var content = AddTree(scene, viewport, z: 0);
        var text = AddChild(content.Root, new Rectangle(4, 3, 12, 3));
        text.SetLayoutElement(new FixedSizeElement(12, 3), LeafLayout.Instance);
        text.Set(new TextContentComponent("one two three four"));
        var coveringTile = AddChild(content.Root, new Rectangle(9, 4, 2, 1), z: 2);
        SetPaint(coveringTile, background: Red);
        var decoration = AddTree(scene, viewport, z: 1);
        var border = AddChild(decoration.Root, new Rectangle(12, 3, 7, 5));
        SetPaint(border, border: Border.Uniform(LengthValue.FromPercentage(10), color: Red));
        var stage = CreateStage();

        var partial = CreateFullState(scene, viewport);
        Assert.True(await stage.ExecuteAsync(partial));
        Assert.Equal(Red, partial.Buffer![9, 4].Background);

        content.Destroy(coveringTile);
        var full = CreateFullState(scene, viewport);
        Assert.True(await stage.ExecuteAsync(full));
        Assert.Equal(' ', full.Buffer![9, 4].Rune.Value);
        Assert.Equal(Blue, full.Buffer[9, 4].Background);
        Assert.Equal('t', full.Buffer[8, 3].Rune.Value);
        Assert.Equal('┏', full.Buffer[12, 3].Rune.Value);

        foreach (var (x, y) in Cells(viewport))
        {
            if (!dirtyRegion.Contains(x, y))
                partial.Buffer[x, y] = Cell.NoChange;
        }

        partial.Clip = Optional<Rectangle>.From(dirtyRegion);
        partial.ForceFull = false;
        Assert.True(await stage.ExecuteAsync(partial));

        foreach (var (x, y) in Cells(viewport))
        {
            var expected = dirtyRegion.Contains(x, y) ? full.Buffer[x, y] : Cell.NoChange;
            Assert.Equal(expected, partial.Buffer[x, y]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dirty_redraw_includes_content_outside_the_layout_bounds(bool paintChild)
    {
        var viewport = new Rectangle(0, 0, 8, 1);
        var dirtyRegion = new Rectangle(4, 0, 1, 1);
        var scene = new RenderScene();
        var tree = AddTree(scene, viewport, z: 0);
        var bounds = new Rectangle(0, 0, 1, 1);
        var parent = AddChild(tree.Root, bounds);
        parent.Set(new LayoutBoxComponent(bounds, new Rectangle(0, 0, 5, 1)));
        var node = paintChild ? AddChild(parent, dirtyRegion) : parent;
        var canvas = new CanvasCommandList();
        canvas.Write(paintChild ? 0 : 4, 0, "X", fg: Red);
        node.Set(new CanvasComponent(canvas));
        var stage = CreateStage();
        var full = CreateFullState(scene, viewport);
        var partial = CreateFullState(scene, viewport);
        partial.ForceFull = false;
        partial.Clip = Optional<Rectangle>.From(dirtyRegion);

        Assert.True(await stage.ExecuteAsync(full));
        Assert.Equal('X', full.Buffer![4, 0].Rune.Value);
        Assert.True(await stage.ExecuteAsync(partial));
        Assert.Equal(full.Buffer[4, 0], partial.Buffer![4, 0]);
    }

    private static RenderStage CreateStage()
        => new(new SceneRenderEngine(new RenderTreeEngine()), Units, Properties);

    private static PipelineState CreateFullState(RenderScene scene, Rectangle viewport)
        => new(scene.Trees[0].Root, scene, diagnostics: null)
        {
            Viewport = viewport,
            Buffer = new CellBuffer(viewport.Width, viewport.Height),
            Clip = Optional<Rectangle>.From(viewport),
            ForceFull = true
        };

    private static RenderTree AddTree(RenderScene scene, Rectangle viewport, int z)
    {
        var tree = RenderTree.Create(z);
        tree.Root.Set(new LayoutBoxComponent(viewport, viewport));
        scene.Add(tree);
        return tree;
    }

    private static Node AddChild(Node root, Rectangle bounds, int z = 0)
    {
        var child = root.AddRenderableChild();
        child.Set(new LayoutBoxComponent(bounds, bounds));
        child.Set(new ZIndexComponent(z));
        return child;
    }

    private static void SetPaint(Node node, RgbaColor? background = null, Border? border = null)
    {
        var props = RenderProps.Default;
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(props with
        {
            BackgroundColor = background ?? props.BackgroundColor,
            Border = border ?? props.Border
        }));
    }

    private static IEnumerable<(int X, int Y)> Cells(Rectangle bounds)
    {
        for (var y = bounds.Y; y < bounds.Bottom; y++)
        {
            for (var x = bounds.X; x < bounds.Right; x++)
                yield return (x, y);
        }
    }
}

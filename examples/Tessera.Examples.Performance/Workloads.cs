using Tessera.Core;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Surface;
using Tessera.Core.Values;

namespace Tessera.Examples.Performance;

internal static class Workloads
{
    private static readonly UnitConverter Units = new([]);
    private static readonly PropertyResolver Properties = new(AmbientPropertyContext.Empty);

    public static Func<int, ValueTask> Render(bool partial)
    {
        var viewport = new Rectangle(0, 0, 240, 80);
        var markerBounds = new Rectangle(120, 40, 1, 1);
        var tree = RenderTree.Create();
        tree.Root.Set(new LayoutBoxComponent(viewport, viewport));

        var colors = new[]
        {
            Paint(new RgbaColor(25, 46, 69)),
            Paint(new RgbaColor(29, 95, 107)),
            Paint(new RgbaColor(67, 72, 107)),
            Paint(new RgbaColor(113, 70, 78))
        };

        for (var row = 0; row < 10; row++)
        {
            for (var column = 0; column < 16; column++)
            {
                var tile = tree.Root.AddRenderableChild();
                var bounds = new Rectangle(column * 15, row * 8, 15, 8);
                var layer = (row + column) % colors.Length;
                tile.Set(new LayoutBoxComponent(bounds, bounds));
                tile.Set(new ZIndexComponent(layer));
                tile.Set(colors[layer]);
            }
        }

        var marker = tree.Root.AddRenderableChild();
        marker.Set(new LayoutBoxComponent(markerBounds, markerBounds));
        marker.Set(new ZIndexComponent(colors.Length));
        var markerColors = new[] { Paint(new RgbaColor(255, 196, 0)), Paint(new RgbaColor(0, 220, 160)) };
        marker.Set(markerColors[0]);

        var scene = new RenderScene();
        scene.Add(tree);
        var renderer = new SceneRenderEngine(new RenderTreeEngine());
        var stage = new RenderStage(renderer, Units, Properties);
        var context = new RenderContext(viewport, viewport, Units, Properties);
        var surface = renderer.Render(scene, in context);
        var state = new PipelineState(tree.Root, scene, diagnostics: null)
        {
            Viewport = viewport,
            Buffer = surface,
            Clip = Optional<Rectangle>.From(partial ? markerBounds : viewport),
            ForceFull = !partial
        };

        return async iteration =>
        {
            var color = markerColors[iteration % markerColors.Length];
            marker.Set(color);
            await stage.ExecuteAsync(state).ConfigureAwait(false);
            if (state.Buffer![markerBounds.X, markerBounds.Y].Background != color.Base.BackgroundColor)
                throw new InvalidOperationException("The redraw did not update the marker.");
        };
    }

    public static Func<int, ValueTask> Layout()
    {
        const int depth = 24;
        const int leafCount = 64;
        var graph = new NodeGraph();
        var root = graph.Create();
        var parent = root;
        var element = new BoxElement();
        var column = LinearLayout.Simple(Axis.Column);
        for (var i = 0; i < depth; i++)
        {
            parent.SetLayoutElement(element, column);
            var child = graph.Create();
            parent.AddChild(child);
            parent = child;
        }

        var row = LinearLayout.Simple(Axis.Row) with { Wrap = Wrap.Wrap };
        parent.SetLayoutElement(element, row);
        var leaf = new FixedSizeElement(new Size(15, 2));
        for (var i = 0; i < leafCount; i++)
        {
            var child = graph.Create();
            child.SetLayoutElement(leaf, LeafLayout.Instance);
            parent.AddChild(child);
        }
        var lastLeaf = parent.Children.Last();

        var engine = new LayoutEngine([new LinearLayoutAlgorithm(), new LeafLayoutAlgorithm()]);
        var context = engine.CreateContext(Units, Properties);

        return iteration =>
        {
            var isWide = iteration % 2 == 0;
            var bounds = new Rectangle(0, 0, isWide ? 240 : 225, 80);
            engine.ArrangeSubtree(in context, root, bounds);
            var expected = isWide ? new Rectangle(225, 6, 15, 2) : new Rectangle(45, 8, 15, 2);
            if (!lastLeaf.TryGetLayoutBox(out var box) || box.Bounds != expected)
                throw new InvalidOperationException("The layout did not reposition the last leaf.");

            return ValueTask.CompletedTask;
        };
    }

    public static Func<int, ValueTask> Invalidation()
    {
        const int siblingCount = 400;
        var graph = new NodeGraph();
        var root = graph.Create();
        var siblings = new Node[siblingCount];
        for (var i = 0; i < siblings.Length; i++)
        {
            siblings[i] = graph.Create();
            root.AddChild(siblings[i]);
        }
        var service = new InvalidationService();

        return _ =>
        {
            foreach (var sibling in siblings)
                service.InvalidateLayout(sibling);

            var snapshot = service.Drain(root, diagnostics: null);
            if (snapshot.LayoutRoots.Count != siblingCount)
                throw new InvalidOperationException("The invalidation batch lost layout roots.");

            return ValueTask.CompletedTask;
        };
    }

    private static PropertySet<RenderProps, RenderPropsPatch> Paint(RgbaColor color)
        => PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(BackgroundColor: color));
}

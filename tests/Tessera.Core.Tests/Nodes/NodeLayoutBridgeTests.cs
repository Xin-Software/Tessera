using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Nodes;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Nodes;

public sealed class NodeLayoutBridgeTests
{
    private sealed class TestElement(Size desiredContentSize) : ILayoutElement
    {
        public Size Measure(BoxConstraints constraints)
        {
            var (w, h) = constraints.Constrain(desiredContentSize.Width, desiredContentSize.Height);
            return new Size(w, h);
        }
    }

    private static (LayoutEngine Engine, LayoutContext Ctx) CreateEngineAndContext()
    {
        var engine = new LayoutEngine(new ILayoutAlgorithm[]
        {
            new LeafLayoutAlgorithm(),
            new LinearLayoutAlgorithm()
        });

        var resolver = new PropertyResolver(AmbientPropertyContext.Empty);
        var ctx = engine.CreateContext(new UnitConverter(Array.Empty<IUnitConversion>()), resolver);
        return (engine, ctx);
    }

    [Fact]
    public void ArrangeSubtree_WritesLayoutBoxComponents()
    {
        var graph = new NodeGraph();
        var (engine, ctx) = CreateEngineAndContext();

        var root = graph.Create();
        root.SetLayoutElement(
            element: new TestElement(Size.Empty),
            definition: new LinearLayout(
                MainAxis: Axis.Row,
                Wrap: Wrap.None,
                CrossAxisAlignment: Alignment.Stretch,
                MainAxisDistribution: Distribution.Start));

        var a = graph.Create();
        a.SetLayoutElement(
            element: new TestElement(new Size(3, 2)),
            definition: LeafLayout.Instance);

        var b = graph.Create();
        b.SetLayoutElement(
            element: new TestElement(new Size(2, 1)),
            definition: LeafLayout.Instance);

        // Preserve order A then B: AddChild inserts at front.
        root.AddChild(b);
        root.AddChild(a);

        engine.ArrangeSubtree(in ctx, root, new Rectangle(0, 0, 10, 5));

        Assert.True(root.TryGet<LayoutBoxComponent>(out var rootBox));
        Assert.Equal(new Rectangle(0, 0, 10, 5), rootBox.Bounds);

        Assert.True(a.TryGet<LayoutBoxComponent>(out var aBox));
        Assert.True(b.TryGet<LayoutBoxComponent>(out var bBox));

        // Stretch cross-axis to container height (5).
        Assert.Equal(new Rectangle(0, 0, 3, 5), aBox.Bounds);
        Assert.Equal(new Rectangle(3, 0, 2, 5), bBox.Bounds);
    }
}

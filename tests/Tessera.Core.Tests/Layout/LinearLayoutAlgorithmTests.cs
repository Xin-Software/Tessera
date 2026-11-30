using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Values;
using Tessera.Core.BoxModel;
using Xunit;

namespace Tessera.Core.Tests.Layout;

public sealed class LinearLayoutAlgorithmTests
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

    private static Node CreateNode(NodeGraph graph, ILayoutElement element, ILayoutDefinition layout, LayoutPropsPatch? props = null)
    {
        var node = graph.Create();
        node.Set(new LayoutNodeComponent(element, layout));
        if (props is LayoutPropsPatch p)
            node.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(p));
        return node;
    }

    private static void AddChildrenInOrder(Node parent, params Node[] children)
    {
        // AddChild inserts at front, so add in reverse to preserve order.
        for (var i = children.Length - 1; i >= 0; i--)
            parent.AddChild(children[i]);
    }

    [Fact]
    public void Measure_Row_SumsMainAxisAndTakesMaxCross()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var root = CreateNode(graph, new TestElement(Size.Empty), LinearLayout.Simple(Axis.Row));
        var a = CreateNode(graph, new TestElement(new Size(3, 2)), LeafLayout.Instance);
        var b = CreateNode(graph, new TestElement(new Size(2, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b);

        var size = engine.Measure(in ctx, root, new Size(100, 100));

        Assert.Equal(new Size(5, 2), size);
    }

    [Fact]
    public void Arrange_Row_StartDistribution_PositionsSequentially()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var root = CreateNode(graph, new TestElement(Size.Empty), LinearLayout.Simple(Axis.Row));
        var a = CreateNode(graph, new TestElement(new Size(3, 2)), LeafLayout.Instance);
        var b = CreateNode(graph, new TestElement(new Size(2, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 10, 5));

        Assert.Equal(2, result.Children.Count);

        // Cross-axis stretch (Simple() uses Alignment.Stretch)
        Assert.Equal(new Rectangle(0, 0, 3, 5), result.Children[0].Bounds);
        Assert.Equal(new Rectangle(3, 0, 2, 5), result.Children[1].Bounds);
    }

    [Fact]
    public void Arrange_Row_CenterDistribution_AddsLeadingOffset()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var layout = new LinearLayout(
            MainAxis: Axis.Row,
            Wrap: Wrap.None,
            CrossAxisAlignment: Alignment.Stretch,
            MainAxisDistribution: Distribution.Center);

        var root = CreateNode(graph, new TestElement(Size.Empty), layout);
        var a = CreateNode(graph, new TestElement(new Size(3, 2)), LeafLayout.Instance);
        var b = CreateNode(graph, new TestElement(new Size(2, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 10, 5));

        // Total main=5, remaining=5, offset=2
        Assert.Equal(new Rectangle(2, 0, 3, 5), result.Children[0].Bounds);
        Assert.Equal(new Rectangle(5, 0, 2, 5), result.Children[1].Bounds);
    }

    [Fact]
    public void Arrange_Row_RespectsHorizontalMargins()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var root = CreateNode(graph, new TestElement(Size.Empty), LinearLayout.Simple(Axis.Row));

        var a = CreateNode(
            graph,
            new TestElement(new Size(3, 2)),
            LeafLayout.Instance,
            new LayoutPropsPatch(
                Margin: Margin.FromSides(LengthValue.FromCells(0), LengthValue.FromCells(1), LengthValue.FromCells(0), LengthValue.FromCells(1))));
        var b = CreateNode(graph, new TestElement(new Size(2, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 10, 5));

        // First child has left margin=1, right margin=1
        Assert.Equal(new Rectangle(1, 0, 3, 5), result.Children[0].Bounds);
        Assert.Equal(new Rectangle(5, 0, 2, 5), result.Children[1].Bounds);
    }
}

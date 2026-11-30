using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Values;
using Tessera.Core.BoxModel;
using Xunit;

namespace Tessera.Core.Tests.Layout;

public sealed class GridLayoutAlgorithmTests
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
            new GridLayoutAlgorithm()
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
    public void Arrange_LengthTracks_PositionsRowMajor()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var layout = new GridLayout(
            Columns: GridAxisTemplate.Simple(
                GridTrackSize.Length(LengthValue.FromCells(3)),
                GridTrackSize.Length(LengthValue.FromCells(2))),
            Rows: GridAxisTemplate.Simple(
                GridTrackSize.Length(LengthValue.FromCells(2)),
                GridTrackSize.Length(LengthValue.FromCells(3))));

        var root = CreateNode(graph, new TestElement(Size.Empty), layout);
        var a = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        var b = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        var c = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        var d = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b, c, d);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 20, 20));

        Assert.Equal(4, result.Children.Count);
        Assert.Equal(new Rectangle(0, 0, 3, 2), result.Children[0].Bounds);
        Assert.Equal(new Rectangle(3, 0, 2, 2), result.Children[1].Bounds);
        Assert.Equal(new Rectangle(0, 2, 3, 3), result.Children[2].Bounds);
        Assert.Equal(new Rectangle(3, 2, 2, 3), result.Children[3].Bounds);
    }

    [Fact]
    public void Arrange_AddsImplicitRows_WhenChildrenOverflow()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var layout = new GridLayout(
            Columns: GridAxisTemplate.Simple(
                GridTrackSize.Length(LengthValue.FromCells(2)),
                GridTrackSize.Length(LengthValue.FromCells(2))),
            Rows: GridAxisTemplate.Simple(
                GridTrackSize.Length(LengthValue.FromCells(1))));

        var root = CreateNode(graph, new TestElement(Size.Empty), layout);
        var a = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        var b = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        var c = CreateNode(graph, new TestElement(new Size(1, 1)), LeafLayout.Instance);
        AddChildrenInOrder(root, a, b, c);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 4, 4));

        Assert.Equal(3, result.Children.Count);

        // First row height fixed at 1.
        Assert.Equal(new Rectangle(0, 0, 2, 1), result.Children[0].Bounds);
        Assert.Equal(new Rectangle(2, 0, 2, 1), result.Children[1].Bounds);

        // Second row is implicit auto, takes remaining height.
        Assert.Equal(new Rectangle(0, 1, 2, 3), result.Children[2].Bounds);
    }

    [Fact]
    public void Arrange_RespectsChildMargins_WithinCell()
    {
        var (engine, ctx) = CreateEngineAndContext();

        var graph = new NodeGraph();

        var layout = new GridLayout(
            Columns: GridAxisTemplate.Simple(GridTrackSize.Length(LengthValue.FromCells(4))),
            Rows: GridAxisTemplate.Simple(GridTrackSize.Length(LengthValue.FromCells(3))));

        var root = CreateNode(graph, new TestElement(Size.Empty), layout);
        var child = CreateNode(
            graph,
            new TestElement(new Size(1, 1)),
            LeafLayout.Instance,
            new LayoutPropsPatch(
                Margin: Margin.FromSides(
                    top: LengthValue.FromCells(1),
                    right: LengthValue.FromCells(1),
                    bottom: LengthValue.FromCells(0),
                    left: LengthValue.FromCells(1))));
        AddChildrenInOrder(root, child);

        var result = engine.Arrange(in ctx, root, new Rectangle(0, 0, 4, 3));

        Assert.Single(result.Children);
        Assert.Equal(new Rectangle(1, 1, 2, 2), result.Children[0].Bounds);
    }
}

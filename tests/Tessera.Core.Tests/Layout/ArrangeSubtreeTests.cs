using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Layout;

public sealed class ArrangeSubtreeTests
{
    [Fact]
    public void Wraps_using_the_current_constraints_and_leaf_size()
    {
        var graph = new NodeGraph();
        var (engine, context) = CreateLayout();
        var root = CreateNode(graph, LinearLayout.Simple(Axis.Column));
        var row = CreateNode(graph, LinearLayout.Simple(Axis.Row) with { Wrap = Wrap.Wrap });
        var first = CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(3, 2));
        var last = CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(3, 2));
        root.AddChild(row);
        row.AddChild(last);
        row.AddChild(first);

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 6, 10));
        Assert.Equal(new Rectangle(3, 0, 3, 2), last.Get<LayoutBoxComponent>().Bounds);

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 5, 10));
        Assert.Equal(new Rectangle(0, 2, 3, 2), last.Get<LayoutBoxComponent>().Bounds);

        last.UpdateLayoutElement(new FixedSizeElement(2, 2));
        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 5, 10));
        Assert.Equal(new Rectangle(3, 0, 2, 2), last.Get<LayoutBoxComponent>().Bounds);
    }

    [Fact]
    public void Grid_preserves_measurement_at_the_resolved_column_width()
    {
        var graph = new NodeGraph();
        var (engine, context) = CreateLayout();
        var constraints = new List<BoxConstraints>();
        var root = CreateNode(graph, LinearLayout.Simple(Axis.Column));
        var grid = CreateNode(graph, new GridLayout(
            GridAxisTemplate.Simple(GridTrackSize.Auto(), GridTrackSize.Fraction(1)),
            GridAxisTemplate.Simple(GridTrackSize.Auto())));
        var leaf = CreateNode(graph, LeafLayout.Instance, new MeasuredElement(box =>
        {
            constraints.Add(box);
            var (width, _) = box.Constrain(10, 1);
            return new Size(4, width > 4 ? 1 : 3);
        }));
        root.AddChild(grid);
        grid.AddChild(leaf);
        context = context with { AllowVerticalOverflow = true };

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 10, 2));

        Assert.Contains(BoxConstraints.FromAvailableSize(new Size(10, 2)) with { Height = SizeConstraint.Unbounded }, constraints);
        Assert.Contains(BoxConstraints.FromAvailableSize(new Size(4, 2)) with { Height = SizeConstraint.Unbounded }, constraints);
        Assert.Equal(new Rectangle(0, 0, 4, 3), leaf.Get<LayoutBoxComponent>().Bounds);
    }

    [Fact]
    public void Custom_measurement_can_change_a_previously_measured_sibling()
    {
        var graph = new NodeGraph();
        var (engine, context) = CreateLayout();
        var root = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var left = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var right = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var leaf = CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(1, 1));
        var mutator = CreateNode(graph, LeafLayout.Instance, new MeasuredElement(_ =>
        {
            leaf.UpdateLayoutElement(new FixedSizeElement(3, 1));
            return new Size(1, 1);
        }));
        root.AddChild(right);
        root.AddChild(left);
        left.AddChild(CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(10, 1)));
        left.AddChild(leaf);
        right.AddChild(mutator);

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 10, 2));

        Assert.Equal(3, leaf.Get<LayoutBoxComponent>().Bounds.Width);
    }

    [Fact]
    public void Named_lengths_preserve_external_unit_conversion_calls()
    {
        var graph = new NodeGraph();
        var (engine, context) = CreateLayout();
        var converter = new CountingConverter();
        context = context with { UnitConverter = converter };
        var root = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var row = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var leaf = CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(10, 1));
        leaf.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
            Padding: Padding.FromSides(LengthValue.None, LengthValue.None, LengthValue.None, LengthValue.FromUnits("test", 1)))));
        root.AddChild(row);
        row.AddChild(leaf);

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 10, 2));

        Assert.Equal(3, converter.Calls);
        Assert.Equal(new Rectangle(1, 0, 9, 2), leaf.Get<LayoutBoxComponent>().ContentBounds);
    }

    [Fact]
    public void Custom_arrangement_can_change_a_later_sibling_after_measurement()
    {
        var graph = new NodeGraph();
        var leaf = CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(1, 1));
        var contextSeen = default(LayoutContext);
        var callback = new CallbackLayoutAlgorithm(context =>
        {
            contextSeen = context;
            leaf.UpdateLayoutElement(new FixedSizeElement(3, 1));
        });
        var engine = new LayoutEngine([new LeafLayoutAlgorithm(), new LinearLayoutAlgorithm(), callback]);
        var context = engine.CreateContext(new UnitConverter([]), new PropertyResolver(AmbientPropertyContext.Empty));
        var root = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var row = CreateNode(graph, LinearLayout.Simple(Axis.Row));
        var mutator = CreateNode(graph, new CallbackLayout());
        root.AddChild(row);
        root.AddChild(mutator);
        row.AddChild(CreateNode(graph, LeafLayout.Instance, new FixedSizeElement(10, 1)));
        row.AddChild(leaf);

        engine.ArrangeSubtree(in context, root, new Rectangle(0, 0, 10, 2));

        Assert.Equal(context, contextSeen);
        Assert.Equal(3, leaf.Get<LayoutBoxComponent>().Bounds.Width);
    }

    private sealed class CallbackLayout : ILayoutDefinition;

    private sealed class CallbackLayoutAlgorithm(Action<LayoutContext> onArrange) : LayoutAlgorithmBase<CallbackLayout>
    {
        protected override Size Measure(in LayoutContext ctx, Node node, CallbackLayout layout, Size availableSize)
            => Size.Empty;

        protected override LayoutResult Arrange(in LayoutContext ctx, Node node, CallbackLayout layout, Rectangle bounds)
        {
            onArrange(ctx);
            return new LayoutResult
            {
                Children = [],
                ContentBounds = bounds,
                TotalSize = new Size(bounds.Width, bounds.Height)
            };
        }
    }

    private sealed class CountingConverter : IUnitConverter
    {
        public int Calls { get; private set; }

        public int ConvertToCells(double value, string fromUnit, bool isVertical)
        {
            Calls++;
            return 1;
        }
    }

    private static (LayoutEngine, LayoutContext) CreateLayout()
    {
        var engine = new LayoutEngine([new LeafLayoutAlgorithm(), new LinearLayoutAlgorithm(), new GridLayoutAlgorithm()]);
        return (engine, engine.CreateContext(new UnitConverter([]), new PropertyResolver(AmbientPropertyContext.Empty)));
    }

    private static Node CreateNode(NodeGraph graph, ILayoutDefinition definition, ILayoutElement? element = null)
    {
        var node = graph.Create();
        node.SetLayoutElement(element ?? new BoxElement(), definition);
        return node;
    }
}

using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Layout;

public sealed class LeafLayoutAlgorithmTests
{
    private sealed class TestElement(Size desiredContentSize) : ILayoutElement
    {
        public Size Measure(BoxConstraints constraints)
        {
            var (w, h) = constraints.Constrain(desiredContentSize.Width, desiredContentSize.Height);
            return new Size(w, h);
        }
    }

    [Fact]
    public void Measure_IncludesPaddingAndBorder()
    {
        var engine = new LayoutEngine(new ILayoutAlgorithm[] { new LeafLayoutAlgorithm() });
        var resolver = new PropertyResolver(AmbientPropertyContext.Empty);
        var ctx = engine.CreateContext(new UnitConverter(Array.Empty<IUnitConversion>()), resolver);

        var graph = new NodeGraph();

        var node = graph.Create();
        node.Set(new LayoutNodeComponent(new TestElement(new Size(3, 2)), LeafLayout.Instance));
        node.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
            Border: Border.Uniform(LengthValue.FromCells(1)),
            Padding: Padding.Uniform(LengthValue.FromCells(1)))));

        var size = engine.Measure(in ctx, node, new Size(100, 100));

        // Content 3x2 + padding 2 each axis + border 2 each axis
        Assert.Equal(new Size(7, 6), size);
    }

    [Fact]
    public void Arrange_SetsContentBoundsInsidePaddingAndBorder()
    {
        var engine = new LayoutEngine(new ILayoutAlgorithm[] { new LeafLayoutAlgorithm() });
        var resolver = new PropertyResolver(AmbientPropertyContext.Empty);
        var ctx = engine.CreateContext(new UnitConverter(Array.Empty<IUnitConversion>()), resolver);

        var graph = new NodeGraph();

        var node = graph.Create();
        node.Set(new LayoutNodeComponent(new TestElement(new Size(3, 2)), LeafLayout.Instance));
        node.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
            Border: Border.Uniform(LengthValue.FromCells(1)),
            Padding: Padding.Uniform(LengthValue.FromCells(1)))));

        var result = engine.Arrange(in ctx, node, new Rectangle(0, 0, 7, 6));

        Assert.Equal(new Rectangle(2, 2, 3, 2), result.ContentBounds);
        Assert.Empty(result.Children);
    }
}

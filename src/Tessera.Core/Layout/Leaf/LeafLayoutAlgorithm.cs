using Tessera.Core.Geometry;
using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout.Leaf;

/// <summary>
/// Default algorithm for <see cref="LeafLayout"/>.
/// </summary>
public sealed class LeafLayoutAlgorithm : LayoutAlgorithmBase<LeafLayout>
{
    protected override Size Measure(in LayoutContext ctx, Node node, LeafLayout layout, Size availableSize)
    {
        var element = node.Get<LayoutNodeComponent>().Element;
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, availableSize.Width, availableSize.Height, ctx.UnitConverter);

        var contentAvailableWidth = Math.Max(0, availableSize.Width - insets.HorizontalTotal);
        var contentAvailableHeight = Math.Max(0, availableSize.Height - insets.VerticalTotal);

        var constraints = BoxConstraints.FromAvailableSize(new Size(contentAvailableWidth, contentAvailableHeight));
        if (ctx.AllowVerticalOverflow) constraints = constraints with { Height = SizeConstraint.Unbounded };
        if (element is not (FixedSizeElement or BoxElement))
            ctx.Measurements?.BeforeCallback();
        var contentSize = element.Measure(constraints);

        var (outerWidth, outerHeight) = insets.GetOuterSize(contentSize.Width, contentSize.Height);
        outerWidth = Math.Min(outerWidth, availableSize.Width);
        if (!ctx.AllowVerticalOverflow) outerHeight = Math.Min(outerHeight, availableSize.Height);

        return new Size(outerWidth, outerHeight);
    }

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, LeafLayout layout, Rectangle bounds)
    {
        var element = node.Get<LayoutNodeComponent>().Element;
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, bounds.Width, bounds.Height, ctx.UnitConverter);
        var contentBounds = Inset(bounds, insets);

        return new LayoutResult
        {
            Children = Array.Empty<PositionedBox>(),
            ContentBounds = contentBounds,
            TotalSize = new Size(bounds.Width, bounds.Height)
        };
    }

    private static BoxInsets ResolvePaddingAndBorderInsets(ResolvedLayoutProps props, int availableWidth, int availableHeight, Values.IUnitConverter unitConverter)
    {
        var padding = props.Padding.Resolve(availableWidth, availableHeight, unitConverter);
        var border = props.Border.Resolve(availableWidth, availableHeight, unitConverter);
        return BoxInsets.Combine(padding, border);
    }

    private static Rectangle Inset(Rectangle bounds, BoxInsets insets)
    {
        var x = bounds.X + insets.Left;
        var y = bounds.Y + insets.Top;
        var w = Math.Max(0, bounds.Width - insets.HorizontalTotal);
        var h = Math.Max(0, bounds.Height - insets.VerticalTotal);
        return new Rectangle(x, y, w, h);
    }
}

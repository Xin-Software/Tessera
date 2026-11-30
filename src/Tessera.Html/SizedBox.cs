using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;
using Tessera.Core.Values;

namespace Tessera.Html;

// Keep the element's painted bounds independent of a parent that stretches its children.
internal sealed record SizedBox(LengthValue Width, LengthValue Height, Padding Padding, Border Border, Size? ImagePixels = null) : ILayoutDefinition
{
    private readonly record struct PercentageHeightBasis(int Rows);

    public Size Resolve(Node node, Size containing, in LayoutContext ctx)
    {
        var units = ctx.UnitConverter;
        var padding = Padding.Resolve(containing.Width, containing.Height, units);
        var border = Border.Resolve(containing.Width, containing.Height, units);
        var inset = BoxInsets.Combine(padding, border);
        var basis = containing.Height;
        if (ctx.AllowVerticalOverflow && Height.Unit.UnitType == UnitType.Percentage)
        {
            // The scrollable surface expands after measurement. Keep the containing height
            // that resolved this percentage during the initial layout of this frame.
            if (node.TryGet<PercentageHeightBasis>(out var measured)) basis = measured.Rows;
            else node.Set(new PercentageHeightBasis(basis));
        }
        if (ImagePixels is { } pixels)
            return ResolveImage(pixels, containing, basis, inset, ctx);
        var height = Height.IsAuto ? containing.Height : Height.Resolve(basis, true, units) + inset.VerticalTotal;
        return new Size(
            Width.IsAuto ? containing.Width : Math.Min(containing.Width, Width.Resolve(containing.Width, false, units) + inset.HorizontalTotal),
            ctx.AllowVerticalOverflow ? height : Math.Min(containing.Height, height));
    }

    private Size ResolveImage(Size pixels, Size containing, int heightBasis, BoxInsets inset, in LayoutContext ctx)
    {
        // Work in fractional cells until the final rounding, since a cell is twice as tall as it is wide.
        double ratio = (double)pixels.Width / pixels.Height * HtmlTerminalSession.CellHeight / HtmlTerminalSession.CellWidth;
        double rows = Height.IsAuto ? (double)pixels.Height / HtmlTerminalSession.CellHeight : ResolveLength(Height, heightBasis, true, ctx.UnitConverter);
        double cols = Width.IsAuto ? rows * ratio : ResolveLength(Width, containing.Width, false, ctx.UnitConverter);
        if (Height.IsAuto) rows = cols / ratio;
        if (cols <= 0 || rows <= 0) return Size.Empty;

        int maxWidth = Math.Max(0, containing.Width - inset.HorizontalTotal);
        int maxHeight = (ctx.AllowVerticalOverflow ? int.MaxValue : containing.Height) - inset.VerticalTotal;
        if (Width.IsAuto || Height.IsAuto)
        {
            double scale = Math.Min(1, Math.Min(maxWidth / cols, Math.Max(0, maxHeight) / rows));
            rows *= scale;
            cols *= scale;
        }
        return new Size((int)Math.Min(maxWidth, Math.Ceiling(cols)) + inset.HorizontalTotal,
            (int)Math.Min(Math.Max(0, maxHeight), Math.Ceiling(rows)) + inset.VerticalTotal);
    }

    private static int ResolveLength(LengthValue length, int basis, bool vertical, IUnitConverter units) =>
        Math.Max(length.Value > 0 && basis > 0 ? 1 : 0, length.Resolve(basis, vertical, units));
}

internal sealed class SizedBoxAlgorithm : LayoutAlgorithmBase<SizedBox>
{
    protected override Size Measure(in LayoutContext ctx, Node node, SizedBox layout, Size availableSize)
    {
        var limit = layout.Resolve(node, availableSize, ctx);
        if (layout.ImagePixels.HasValue) return limit;
        var measured = ctx.Engine.Measure(ctx, node.Children.Single(), limit);
        return new Size(layout.Width.IsAuto ? measured.Width : limit.Width, layout.Height.IsAuto ? measured.Height : limit.Height);
    }

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, SizedBox layout, Rectangle bounds)
    {
        var containing = node.Parent.Get<LayoutBoxComponent>().ContentBounds;
        var limit = layout.Resolve(node, new Size(containing.Width, containing.Height), ctx);
        var actual = bounds with { Width = Math.Min(bounds.Width, limit.Width), Height = Math.Min(bounds.Height, limit.Height) };
        var child = node.Children.Single().Get<LayoutNodeComponent>();
        return new LayoutResult
        {
            Children = [new PositionedBox(child.Element, actual)],
            ContentBounds = bounds,
            TotalSize = new Size(bounds.Width, bounds.Height)
        };
    }
}

using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;

namespace Tessera.Html;

// An anonymous line box containing text runs and atomic inline-level boxes.
// Leading HTML whitespace disappears at a wrap. Each box retains its own node
// (including border, intrinsic/explicit size, and keyboard reveal target).
internal sealed record InlineFlow(string Align, IReadOnlyList<InlineSpacing>? Spacing = null, bool FromRight = false) : ILayoutDefinition;
internal readonly record struct InlineSpacing(int Spaces, int Breaks);

internal sealed class InlineFlowAlgorithm : LayoutAlgorithmBase<InlineFlow>
{
    protected override Size Measure(in LayoutContext ctx, Node node, InlineFlow layout, Size available) =>
        Place(ctx, node, layout, new Rectangle(0, 0, available.Width, available.Height), false).TotalSize;

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, InlineFlow layout, Rectangle bounds) =>
        Place(ctx, node, layout, bounds, true);

    private static LayoutResult Place(in LayoutContext ctx, Node node, InlineFlow flow, Rectangle bounds, bool arrange)
    {
        var boxes = new List<PositionedBox>();
        int x = 0, y = 0, height = 0, widest = 0, first = 0, index = 0;
        void EndLine()
        {
            int offset = flow.Align switch
            {
                "center" => Math.Max(0, bounds.Width - x) / 2,
                "right" or "end" => Math.Max(0, bounds.Width - x),
                _ => 0
            };
            for (int i = first; i < boxes.Count && (offset > 0 || flow.FromRight); i++)
            {
                var box = boxes[i];
                var left = flow.FromRight ? bounds.Right - (box.Bounds.X - bounds.X) - box.Bounds.Width : box.Bounds.X + offset;
                boxes[i] = box with { Bounds = box.Bounds with { X = left } };
            }
            widest = Math.Max(widest, x);
            y += Math.Max(height, 1);
            first = boxes.Count;
            x = height = 0;
        }

        foreach (var child in node.Children)
        {
            var spacing = flow.Spacing?[index++] ?? default;
            for (int b = 0; b < spacing.Breaks; b++) EndLine();
            var props = ctx.PropertyResolver.Resolve<LayoutProps, LayoutPropsPatch>(child) ?? LayoutProps.Default;
            var margin = props.Margin.Resolve(bounds.Width, bounds.Height, ctx.UnitConverter);
            var available = new Size(Math.Max(0, bounds.Width - margin.HorizontalTotal), Math.Max(0, bounds.Height - margin.VerticalTotal));
            var size = ctx.Engine.Measure(ctx, child, available);
            int width = size.Width + margin.HorizontalTotal;
            if (x != 0 && (long)x + spacing.Spaces + width > bounds.Width) EndLine();
            if (x != 0) x += spacing.Spaces;
            if (arrange)
                boxes.Add(new(child.Get<LayoutNodeComponent>().Element,
                    new(bounds.X + x + margin.Left, bounds.Y + y + margin.Top, size.Width, size.Height)));
            x += width;
            height = Math.Max(height, size.Height + margin.VerticalTotal);
        }
        int totalHeight = y + height;
        EndLine();
        return new LayoutResult
        {
            Children = boxes, ContentBounds = bounds,
            TotalSize = new(widest, totalHeight)
        };
    }
}

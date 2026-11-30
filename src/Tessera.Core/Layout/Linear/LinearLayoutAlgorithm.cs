using Tessera.Core.Geometry;
using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout.Linear;

/// <summary>
/// Default implementation of the linear layout algorithm.
/// Arranges items in a single axis (row or column) with optional wrapping.
/// </summary>
public sealed class LinearLayoutAlgorithm : LayoutAlgorithmBase<LinearLayout>
{
    protected override Size Measure(in LayoutContext ctx, Node node, LinearLayout layout, Size availableSize)
    {
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, availableSize.Width, availableSize.Height, ctx.UnitConverter);
        var contentAvailableWidth = Math.Max(0, availableSize.Width - insets.HorizontalTotal);
        var contentAvailableHeight = Math.Max(0, availableSize.Height - insets.VerticalTotal);

        var (mainGap, crossGap) = ResolveGap(layout, contentAvailableWidth, contentAvailableHeight, ctx.UnitConverter);
        var availableMain = layout.MainAxis == Axis.Row ? contentAvailableWidth : contentAvailableHeight;

        var lines = new List<(int Main, int Cross)>(capacity: 8);
        var lineMain = 0;
        var lineCross = 0;
        var itemsOnLine = 0;

        void CommitLine()
        {
            lines.Add((lineMain, lineCross));
            itemsOnLine = 0;
            lineMain = 0;
            lineCross = 0;
        }

        foreach (var child in node.Children)
        {
            if (!child.TryGet<LayoutNodeComponent>(out var childLayout))
                continue;

            var childProps = LayoutPropertyResolver.GetResolved(child, in ctx);
            var margin = childProps.Margin.Resolve(contentAvailableWidth, contentAvailableHeight, ctx.UnitConverter);
            var childAvailable = new Size(
                Math.Max(0, contentAvailableWidth - margin.HorizontalTotal),
                Math.Max(0, contentAvailableHeight - margin.VerticalTotal));

            var childSize = ctx.Engine.Measure(in ctx, child, childLayout.Layout, childAvailable);

            var childMain = GetMain(childSize, layout.MainAxis) + GetMain(margin, layout.MainAxis);
            var childCross = GetCross(childSize, layout.MainAxis) + GetCross(margin, layout.MainAxis);

            if (layout.Wrap == Wrap.Wrap && availableMain > 0 && itemsOnLine > 0 && (lineMain + mainGap + childMain) > availableMain)
            {
                CommitLine();
            }

            if (itemsOnLine++ > 0) lineMain += mainGap;
            lineMain += childMain;
            lineCross = Math.Max(lineCross, childCross);
        }

        if (itemsOnLine > 0)
            CommitLine();

        var contentMain = 0;
        var contentCross = Math.Max(0, lines.Count - 1) * crossGap;
        foreach (var (m, c) in lines)
        {
            contentMain = Math.Max(contentMain, m);
            contentCross += c;
        }

        var contentWidth = layout.MainAxis == Axis.Row ? contentMain : contentCross;
        var contentHeight = layout.MainAxis == Axis.Row ? contentCross : contentMain;

        var (outerWidth, outerHeight) = insets.GetOuterSize(contentWidth, contentHeight);
        outerWidth = Math.Min(outerWidth, availableSize.Width);
        if (!ctx.AllowVerticalOverflow) outerHeight = Math.Min(outerHeight, availableSize.Height);

        return new Size(outerWidth, outerHeight);
    }

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, LinearLayout layout, Rectangle bounds)
    {
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, bounds.Width, bounds.Height, ctx.UnitConverter);
        var contentBounds = Inset(bounds, insets);

        var (mainGap, crossGap) = ResolveGap(layout, contentBounds.Width, contentBounds.Height, ctx.UnitConverter);
        var contentMain = layout.MainAxis == Axis.Row ? contentBounds.Width : contentBounds.Height;
        var contentCross = layout.MainAxis == Axis.Row ? contentBounds.Height : contentBounds.Width;

        var measured = new List<(Node Node, ILayoutElement Element, BoxInsets Margin, Size Size, int TotalMain, int TotalCross)>();
        foreach (var child in node.Children)
        {
            if (!child.TryGet<LayoutNodeComponent>(out var childLayout))
                continue;

            var childProps = LayoutPropertyResolver.GetResolved(child, in ctx);
            var margin = childProps.Margin.Resolve(contentBounds.Width, contentBounds.Height, ctx.UnitConverter);
            var childAvailable = new Size(
                Math.Max(0, contentBounds.Width - margin.HorizontalTotal),
                Math.Max(0, contentBounds.Height - margin.VerticalTotal));

            var childSize = ctx.Engine.Measure(in ctx, child, childLayout.Layout, childAvailable);

            measured.Add((
                child,
                childLayout.Element,
                margin,
                childSize,
                TotalMain: GetMain(childSize, layout.MainAxis) + GetMain(margin, layout.MainAxis),
                TotalCross: GetCross(childSize, layout.MainAxis) + GetCross(margin, layout.MainAxis)
            ));
        }

        // Group into lines.
        // Wrap.None preserves the previous behavior: Cross-axis stretch uses the full container cross size.
        var lines = new List<(int StartIndex, int Count, int TotalMain, int LineCross)>(capacity: 8);
        if (layout.Wrap != Wrap.Wrap)
        {
            var totalMain = Math.Max(0, measured.Count - 1) * mainGap;
            for (var i = 0; i < measured.Count; i++)
                totalMain += measured[i].TotalMain;

            if (measured.Count > 0)
                lines.Add((StartIndex: 0, Count: measured.Count, TotalMain: totalMain, LineCross: contentCross));
        }
        else
        {
            var start = 0;
            var lineMain = 0;
            var lineCross = 0;

            void CommitLine(int endExclusive)
            {
                var count = endExclusive - start;
                if (count <= 0)
                    return;

                lines.Add((start, count, lineMain, lineCross));
                start = endExclusive;
                lineMain = 0;
                lineCross = 0;
            }

            for (var i = 0; i < measured.Count; i++)
            {
                var item = measured[i];

                if (contentMain > 0 && i > start && (lineMain + mainGap + item.TotalMain) > contentMain)
                {
                    CommitLine(i);
                }

                if (i > start) lineMain += mainGap;
                lineMain += item.TotalMain;
                lineCross = Math.Max(lineCross, item.TotalCross);
            }

            CommitLine(measured.Count);
        }

        var positioned = new PositionedBox[measured.Count];
        var crossCursor = 0;

        for (var li = 0; li < lines.Count; li++)
        {
            var line = lines[li];
            var remaining = Math.Max(0, contentMain - line.TotalMain);

            var (startOffset, betweenSpacing) = layout.MainAxisDistribution switch
            {
                Distribution.Start => (0, 0),
                Distribution.Center => (remaining / 2, 0),
                Distribution.End => (remaining, 0),
                Distribution.SpaceBetween => (0, line.Count > 1 ? remaining / (line.Count - 1) : 0),
                Distribution.SpaceAround => (line.Count > 0 ? (remaining / (line.Count * 2)) : 0, line.Count > 0 ? remaining / line.Count : 0),
                Distribution.SpaceEvenly => (line.Count > 0 ? remaining / (line.Count + 1) : 0, line.Count > 0 ? remaining / (line.Count + 1) : 0),
                _ => (0, 0)
            };

            var cursor = startOffset;
            for (var ii = 0; ii < line.Count; ii++)
            {
                var idx = line.StartIndex + ii;
                var (_, childElement, margin, childSize, _, _) = measured[idx];

                var childMainSize = GetMain(childSize, layout.MainAxis);
                var childCrossSize = GetCross(childSize, layout.MainAxis);

                var (mainLeading, mainTrailing) = GetMainMargins(margin, layout.MainAxis);
                var (crossLeading, crossTrailing) = GetCrossMargins(margin, layout.MainAxis);

                cursor += mainLeading;

                var availableCrossForChild = Math.Max(0, line.LineCross - crossLeading - crossTrailing);

                var (mainPos, crossPos, crossSize) = layout.CrossAxisAlignment switch
                {
                    Alignment.Start => (cursor, crossCursor + crossLeading, childCrossSize),
                    Alignment.End => (cursor, crossCursor + crossLeading + Math.Max(0, availableCrossForChild - childCrossSize), childCrossSize),
                    Alignment.Center => (cursor, crossCursor + crossLeading + Math.Max(0, (availableCrossForChild - childCrossSize) / 2), childCrossSize),
                    Alignment.Stretch => (cursor, crossCursor + crossLeading, availableCrossForChild),
                    _ => (cursor, crossCursor + crossLeading, childCrossSize)
                };

                var rect = layout.MainAxis == Axis.Row
                    ? new Rectangle(contentBounds.X + mainPos, contentBounds.Y + crossPos, childMainSize, crossSize)
                    : new Rectangle(contentBounds.X + crossPos, contentBounds.Y + mainPos, crossSize, childMainSize);

                positioned[idx] = new PositionedBox(childElement, rect);

                cursor += childMainSize + mainTrailing;
                if (ii < line.Count - 1)
                    cursor += mainGap + betweenSpacing;
            }

            crossCursor += line.LineCross + crossGap;
        }

        return new LayoutResult
        {
            Children = positioned,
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

    private static (int Main, int Cross) ResolveGap(LinearLayout layout, int width, int height, Values.IUnitConverter units)
    {
        var row = layout.Gap.RowGap.Resolve(height, true, units);
        var column = layout.Gap.ColumnGap.Resolve(width, false, units);
        return layout.MainAxis == Axis.Row ? (column, row) : (row, column);
    }

    private static int GetMain(Size size, Axis axis) => axis == Axis.Row ? size.Width : size.Height;
    private static int GetCross(Size size, Axis axis) => axis == Axis.Row ? size.Height : size.Width;
    private static int GetMain(BoxInsets insets, Axis axis) => axis == Axis.Row ? insets.HorizontalTotal : insets.VerticalTotal;
    private static int GetCross(BoxInsets insets, Axis axis) => axis == Axis.Row ? insets.VerticalTotal : insets.HorizontalTotal;

    private static (int Leading, int Trailing) GetMainMargins(BoxInsets margin, Axis axis)
        => axis == Axis.Row ? (margin.Left, margin.Right) : (margin.Top, margin.Bottom);

    private static (int Leading, int Trailing) GetCrossMargins(BoxInsets margin, Axis axis)
        => axis == Axis.Row ? (margin.Top, margin.Bottom) : (margin.Left, margin.Right);
}


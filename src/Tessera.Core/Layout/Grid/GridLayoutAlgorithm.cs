using Tessera.Core.Geometry;
using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout.Grid;

/// <summary>
/// Default implementation of the grid layout algorithm.
/// Computes grid track sizes and positions items in a two-dimensional grid.
/// </summary>
public sealed class GridLayoutAlgorithm : LayoutAlgorithmBase<GridLayout>
{
    protected override Size Measure(in LayoutContext ctx, Node node, GridLayout layout, Size availableSize)
    {
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, availableSize.Width, availableSize.Height, ctx.UnitConverter);
        var contentAvailableWidth = Math.Max(0, availableSize.Width - insets.HorizontalTotal);
        var contentAvailableHeight = Math.Max(0, availableSize.Height - insets.VerticalTotal);

        var available = new Size(contentAvailableWidth, contentAvailableHeight);
        var tracks = SizeTracks(ctx, layout, CollectChildren(node), available, stretchRows: false);
        var contentWidth = Math.Min(available.Width, Sum(tracks.Columns) + (tracks.Columns.Length - 1) * tracks.ColumnGap);
        var contentHeight = Sum(tracks.Rows) + (tracks.Rows.Length - 1) * tracks.RowGap;

        var (outerWidth, outerHeight) = insets.GetOuterSize(contentWidth, contentHeight);
        outerWidth = Math.Min(outerWidth, availableSize.Width);
        if (!ctx.AllowVerticalOverflow) outerHeight = Math.Min(outerHeight, availableSize.Height);

        return new Size(outerWidth, outerHeight);
    }

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, GridLayout layout, Rectangle bounds)
    {
        var layoutProps = LayoutPropertyResolver.GetResolved(node, in ctx);

        var insets = ResolvePaddingAndBorderInsets(layoutProps, bounds.Width, bounds.Height, ctx.UnitConverter);
        var contentBounds = Inset(bounds, insets);

        var children = CollectChildren(node);
        var tracks = SizeTracks(ctx, layout, children, new Size(contentBounds.Width, contentBounds.Height), stretchRows: true);
        var colOffsets = BuildOffsets(tracks.Columns, tracks.ColumnGap);
        var rowOffsets = BuildOffsets(tracks.Rows, tracks.RowGap);

        var positioned = new PositionedBox[children.Count];
        for (var i = 0; i < children.Count; i++)
        {
            var m = tracks.Children[i];
            var (childNode, childLayout) = children[i];

            var cellX = contentBounds.X + colOffsets[m.Col];
            var cellY = contentBounds.Y + rowOffsets[m.Row];
            var cellW = tracks.Columns[m.Col];
            var cellH = tracks.Rows[m.Row];

            // Stretch-to-cell semantics (minus margins).
            var x = cellX + m.Margin.Left;
            var y = cellY + m.Margin.Top;
            var w = Math.Max(0, cellW - m.Margin.HorizontalTotal);
            var h = Math.Max(0, cellH - m.Margin.VerticalTotal);

            positioned[i] = new PositionedBox(childLayout.Element, new Rectangle(x, y, w, h));
        }

        return new LayoutResult
        {
            Children = positioned,
            ContentBounds = contentBounds,
            TotalSize = new Size(bounds.Width, bounds.Height)
        };
    }

    private sealed record TrackLayout(int[] Columns, int[] Rows, int ColumnGap, int RowGap, ChildMeasure[] Children);

    private static TrackLayout SizeTracks(in LayoutContext ctx, GridLayout layout,
        IReadOnlyList<(Node Node, LayoutNodeComponent LayoutNode)> children, Size available, bool stretchRows)
    {
        var columns = ExpandOrDefault(layout.Columns);
        var rows = ExpandOrDefault(layout.Rows);
        EnsureImplicitRows(rows, columns.Count, children.Count);
        var columnGap = layout.Gap.ColumnGap.Resolve(available.Width, false, ctx.UnitConverter);
        var rowGap = layout.Gap.RowGap.Resolve(available.Height, true, ctx.UnitConverter);
        var width = Math.Max(0, available.Width - (columns.Count - 1) * columnGap);
        var height = Math.Max(0, available.Height - (rows.Count - 1) * rowGap);
        var measures = columns.Any(track => track.IsAuto)
            ? MeasureChildren(ctx, children, columns.Count, available)
            : Array.Empty<ChildMeasure>();
        var widths = ResolveAxisSizes(ctx, columns, width, false, measures,
            static m => m.Col, static m => m.Size.Width + m.Margin.HorizontalTotal);

        // Wrapping text can grow taller once its column has been sized.
        measures = MeasureChildren(ctx, children, columns.Count, available, widths, measures);
        var heights = ResolveAxisSizes(ctx, rows, height, true, measures,
            static m => m.Row, static m => m.Size.Height + m.Margin.VerticalTotal, stretchRows);
        return new TrackLayout(widths, heights, columnGap, rowGap, measures);
    }

    private readonly record struct ChildMeasure(int Col, int Row, Size Size, BoxInsets Margin);

    private static List<GridTrackSize> ExpandOrDefault(GridAxisTemplate template)
    {
        var expanded = template.Expand();
        if (expanded.Count == 0)
            return new List<GridTrackSize> { GridTrackSize.Auto() };

        return expanded.ToList();
    }

    private static void EnsureImplicitRows(List<GridTrackSize> rows, int columnCount, int childCount)
    {
        columnCount = Math.Max(1, columnCount);
        if (childCount <= 0)
            return;

        var requiredRows = (int)Math.Ceiling(childCount / (double)columnCount);
        while (rows.Count < requiredRows)
            rows.Add(GridTrackSize.Auto());
    }

    private static ChildMeasure[] MeasureChildren(
        in LayoutContext ctx,
        IReadOnlyList<(Node Node, LayoutNodeComponent LayoutNode)> children,
        int columnCount,
        Size contentAvailable, int[]? columnWidths = null, ChildMeasure[]? initial = null)
    {
        columnCount = Math.Max(1, columnCount);

        var measures = new ChildMeasure[children.Count];
        for (var i = 0; i < children.Count; i++)
        {
            var (childNode, childLayout) = children[i];
            var row = i / columnCount;
            var col = i % columnCount;

            if (initial is { Length: > 0 } && columnWidths![col] == contentAvailable.Width)
            {
                measures[i] = initial[i];
                continue;
            }
            var childProps = LayoutPropertyResolver.GetResolved(childNode, in ctx);
            var margin = childProps.Margin.Resolve(contentAvailable.Width, contentAvailable.Height, ctx.UnitConverter);
            var childAvailable = new Size(
                Math.Max(0, (columnWidths?[col] ?? contentAvailable.Width) - margin.HorizontalTotal),
                Math.Max(0, contentAvailable.Height - margin.VerticalTotal));

            var childSize = ctx.Engine.Measure(in ctx, childNode, childLayout.Layout, childAvailable);
            measures[i] = new ChildMeasure(col, row, childSize, margin);
        }

        return measures;
    }

    private static IReadOnlyList<(Node Node, LayoutNodeComponent LayoutNode)> CollectChildren(Node node)
    {
        var list = new List<(Node, LayoutNodeComponent)>();
        foreach (var child in node.Children)
        {
            if (!child.TryGet<LayoutNodeComponent>(out var layoutNode))
                continue;
            list.Add((child, layoutNode));
        }
        return list;
    }

    private static int[] ResolveAxisSizes(
        in LayoutContext ctx,
        IReadOnlyList<GridTrackSize> tracks,
        int axisAvailable,
        bool isVertical,
        IReadOnlyList<ChildMeasure> childMeasures,
        Func<ChildMeasure, int> selectTrackIndex,
        Func<ChildMeasure, int> selectAxisSizeWithMargin, bool stretchAuto = true)
    {
        var unitConverter = ctx.UnitConverter;

        var sizes = new int[tracks.Count];
        var autoRequired = new int[tracks.Count];

        // Content-based minimum sizes for auto tracks.
        for (var i = 0; i < childMeasures.Count; i++)
        {
            var m = childMeasures[i];
            var trackIndex = selectTrackIndex(m);
            if ((uint)trackIndex >= (uint)tracks.Count)
                continue;

            if (!tracks[trackIndex].IsAuto)
                continue;

            autoRequired[trackIndex] = Math.Max(autoRequired[trackIndex], selectAxisSizeWithMargin(m));
        }

        var fixedSum = 0;
        var frTotal = 0.0;
        var frTracks = new List<(int Index, double Weight)>(capacity: tracks.Count);
        var autoTracks = new List<int>(capacity: tracks.Count);

        for (var i = 0; i < tracks.Count; i++)
        {
            var t = tracks[i];
            if (t.IsLength)
            {
                sizes[i] = t.Match(
                    onAuto: () => 0,
                    onLength: lv => lv.Resolve(axisAvailable, isVertical, unitConverter),
                    onFraction: _ => 0);
                fixedSum += sizes[i];
                continue;
            }

            if (t.IsAuto)
            {
                sizes[i] = autoRequired[i];
                fixedSum += sizes[i];
                autoTracks.Add(i);
                continue;
            }

            if (t.IsFraction)
            {
                var weight = t.Match(
                    onAuto: () => 0.0,
                    onLength: _ => 0.0,
                    onFraction: fr => fr);
                frTotal += weight;
                frTracks.Add((i, weight));
            }
        }

        var remaining = Math.Max(0, axisAvailable - fixedSum);
        if (remaining == 0)
            return sizes;

        if (frTracks.Count > 0 && frTotal > 0)
        {
            DistributeRemaining(sizes, remaining, frTracks.Select(static t => (t.Index, t.Weight)).ToList());
        }
        else if (stretchAuto && autoTracks.Count > 0)
        {
            // If there are no fraction tracks, let auto tracks absorb the remaining space.
            var weights = autoTracks.Select(static idx => (idx, 1.0)).ToList();
            DistributeRemaining(sizes, remaining, weights);
        }

        return sizes;
    }

    private static void DistributeRemaining(int[] sizes, int remaining, List<(int Index, double Weight)> weights)
    {
        var total = 0.0;
        for (var i = 0; i < weights.Count; i++)
            total += weights[i].Weight;

        if (total <= 0)
            return;

        var allocations = new (int Index, int Amount, double Fraction)[weights.Count];
        var used = 0;

        for (var i = 0; i < weights.Count; i++)
        {
            var (idx, w) = weights[i];
            var exact = remaining * (w / total);
            var amount = (int)Math.Floor(exact);
            allocations[i] = (idx, amount, exact - amount);
            used += amount;
        }

        var leftover = remaining - used;
        if (leftover > 0)
        {
            Array.Sort(allocations, static (a, b) => b.Fraction.CompareTo(a.Fraction));
            for (var i = 0; i < allocations.Length && leftover > 0; i++)
            {
                allocations[i].Amount += 1;
                leftover--;
            }
        }

        for (var i = 0; i < allocations.Length; i++)
        {
            var a = allocations[i];
            sizes[a.Index] += a.Amount;
        }
    }

    private static int[] BuildOffsets(int[] sizes, int gap)
    {
        var offsets = new int[sizes.Length + 1];
        for (var i = 0; i < sizes.Length; i++)
            offsets[i + 1] = offsets[i] + sizes[i] + gap;

        return offsets;
    }

    private static int Sum(int[] values)
    {
        var sum = 0;
        for (var i = 0; i < values.Length; i++)
            sum += values[i];
        return sum;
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


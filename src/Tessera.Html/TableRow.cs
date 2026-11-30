using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;

namespace Tessera.Html;

internal readonly record struct TableCellSpan(int Count);
internal sealed record TableRow(TableColumns Columns) : ILayoutDefinition;

// All rows in one table (including its row groups) negotiate the same tracks.
internal sealed class TableColumns
{
    private readonly List<Node> _rows = [];
    private readonly Dictionary<int, int[]> _widths = [];
    public void Add(Node row) => _rows.Add(row);
    public static int Span(Node cell) => cell.TryGet<TableCellSpan>(out var span) ? span.Count : 1;

    public int[] Resolve(in LayoutContext ctx, Size available)
    {
        if (_widths.TryGetValue(available.Width, out var cached)) return cached;
        int count = _rows.Max(row => row.Children.Sum(Span));
        var preferred = new int[count];
        var spanning = new List<(int Start, int Span, int Width)>();
        foreach (var row in _rows)
        {
            int index = 0;
            foreach (var cell in row.Children)
            {
                int span = Span(cell);
                int width = ctx.Engine.Measure(ctx, cell, available).Width;
                if (span == 1) preferred[index] = Math.Max(preferred[index], width);
                else spanning.Add((index, span, width));
                index += span;
            }
        }

        int gap = Gap(count, available.Width);
        foreach (var (start, span, width) in spanning)
        {
            var tracks = preferred.AsSpan(start, span);
            int existing = (span - 1) * gap;
            int broadest = 0;
            for (int i = 0; i < tracks.Length; i++)
            {
                existing += tracks[i];
                if (tracks[i] > tracks[broadest]) broadest = i;
            }
            // Add any missing space to the broadest track; preserve narrow labels.
            if (width > existing) tracks[broadest] += width - existing;
        }

        // Cap broad columns first so a wrapped headline leaves room for its rank.
        int budget = Math.Max(0, available.Width - Math.Max(0, count - 1) * gap);
        if (preferred.Sum(w => (long)w) > budget)
        {
            int lo = 0, hi = available.Width;
            while (lo < hi)
            {
                int mid = lo + (hi - lo + 1) / 2;
                if (preferred.Sum(w => (long)Math.Min(w, mid)) <= budget) lo = mid;
                else hi = mid - 1;
            }
            int left = budget - preferred.Sum(w => Math.Min(w, lo));
            for (int i = 0; i < count; i++)
                if (preferred[i] > lo) preferred[i] = lo + (left-- > 0 ? 1 : 0);
        }
        return _widths[available.Width] = preferred;
    }

    public static int Gap(int columns, int width) => columns > 1 && width >= columns * 2 - 1 ? 1 : 0;
}

internal sealed class TableRowAlgorithm : LayoutAlgorithmBase<TableRow>
{
    protected override Size Measure(in LayoutContext ctx, Node node, TableRow row, Size available) =>
        Place(ctx, node, row, new(0, 0, available.Width, available.Height), false).TotalSize;

    protected override LayoutResult Arrange(in LayoutContext ctx, Node node, TableRow row, Rectangle bounds) =>
        Place(ctx, node, row, bounds, true);

    private static LayoutResult Place(in LayoutContext ctx, Node node, TableRow row, Rectangle bounds, bool arrange)
    {
        // Intrinsic widths depend on the containing width. Row height (which differs
        // between measure and arrange) must never change column alignment.
        var tracks = row.Columns.Resolve(ctx, new(bounds.Width, bounds.Height));
        int gap = TableColumns.Gap(tracks.Length, bounds.Width);
        int x = 0, height = 0, index = 0;
        var boxes = new List<PositionedBox>();
        foreach (var cell in node.Children)
        {
            int span = TableColumns.Span(cell);
            int width = (span - 1) * gap;
            for (int i = 0; i < span; i++) width += tracks[index++];
            if (arrange)
                boxes.Add(new(cell.Get<LayoutNodeComponent>().Element, new(bounds.X + x, bounds.Y, width, bounds.Height)));
            else
                height = Math.Max(height, ctx.Engine.Measure(ctx, cell, new(width, bounds.Height)).Height);
            x += width + gap;
        }
        return new LayoutResult { Children = boxes, ContentBounds = bounds, TotalSize = new(Math.Max(0, x - gap), height) };
    }
}

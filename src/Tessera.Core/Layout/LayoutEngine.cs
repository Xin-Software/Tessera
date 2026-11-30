using Tessera.Core.Geometry;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout;

/// <summary>
/// Facade for performing layout operations.
/// Dispatches to the appropriate layout algorithm based on the layout type.
/// </summary>
public sealed class LayoutEngine
{
    private readonly IReadOnlyDictionary<Type, ILayoutAlgorithm> _algorithms;

    public LayoutEngine(IEnumerable<ILayoutAlgorithm> algorithms)
    {
        if (algorithms == null)
            throw new ArgumentNullException(nameof(algorithms));

        var dict = new Dictionary<Type, ILayoutAlgorithm>();
        foreach (var algorithm in algorithms)
        {
            if (algorithm == null)
                continue;

            if (!dict.TryAdd(algorithm.LayoutType, algorithm))
                throw new ArgumentException($"Multiple layout algorithms registered for layout type {algorithm.LayoutType}.", nameof(algorithms));
        }

        _algorithms = dict;
    }

    public LayoutContext CreateContext(Tessera.Core.Values.IUnitConverter unitConverter, IPropertyResolver propertyResolver, int layoutPropsContextVersion = 0)
        => new(
            this,
            unitConverter ?? throw new ArgumentNullException(nameof(unitConverter)),
            propertyResolver ?? throw new ArgumentNullException(nameof(propertyResolver)),
            layoutPropsContextVersion);

    public Size Measure(in LayoutContext ctx, Node node, Size availableSize)
    {
        if (!node.TryGet<LayoutNodeComponent>(out var component))
            throw new InvalidOperationException($"{node} is missing {nameof(LayoutNodeComponent)}.");

        return Measure(in ctx, node, component.Layout, availableSize);
    }

    public Size Measure(in LayoutContext ctx, Node node, ILayoutDefinition layout, Size availableSize)
    {
        if (!_algorithms.TryGetValue(layout.GetType(), out var algorithm))
            throw new InvalidOperationException($"No layout algorithm registered for layout type {layout.GetType()}.");

        if (ctx.Measurements is not { } measurements)
            return algorithm.Measure(in ctx, node, layout, availableSize);

        if (!IsBuiltIn(algorithm))
        {
            measurements.BeforeCallback();
            var publicContext = ctx with { UnitConverter = measurements.UnitConverter, Measurements = null };
            return algorithm.Measure(in publicContext, node, layout, availableSize);
        }

        var key = new LayoutMeasurements.Key(node, layout, availableSize, ctx.AllowVerticalOverflow);
        if (measurements.TryGet(key, out var size))
            return size;

        var callbackVersion = measurements.CallbackVersion;
        size = algorithm.Measure(in ctx, node, layout, availableSize);
        if (measurements.CallbackVersion == callbackVersion)
            measurements.Store(key, size);
        return size;
    }

    public LayoutResult Arrange(in LayoutContext ctx, Node node, Rectangle bounds)
    {
        if (!node.TryGet<LayoutNodeComponent>(out var component))
            throw new InvalidOperationException($"{node} is missing {nameof(LayoutNodeComponent)}.");

        return Arrange(in ctx, node, component.Layout, bounds);
    }

    public LayoutResult Arrange(in LayoutContext ctx, Node node, ILayoutDefinition layout, Rectangle bounds)
    {
        if (!_algorithms.TryGetValue(layout.GetType(), out var algorithm))
            throw new InvalidOperationException($"No layout algorithm registered for layout type {layout.GetType()}.");

        if (ctx.Measurements is { } measurements && !IsBuiltIn(algorithm))
        {
            measurements.BeforeCallback();
            var publicContext = ctx with { UnitConverter = measurements.UnitConverter, Measurements = null };
            return algorithm.Arrange(in publicContext, node, layout, bounds);
        }

        return algorithm.Arrange(in ctx, node, layout, bounds);
    }


    /// <summary>
    /// Arranges a node and all layout-participating descendants, writing <see cref="LayoutBoxComponent"/> to each arranged node.
    /// Only children with <see cref="LayoutNodeComponent"/> are considered (others are skipped).
    /// </summary>
    public void ArrangeSubtree(in LayoutContext ctx, Node root, Rectangle bounds)
    {
        var measurements = new LayoutMeasurements(ctx.UnitConverter);
        var pass = ctx with { UnitConverter = measurements, Measurements = measurements };
        ArrangeSubtreeCore(in pass, root, bounds);
    }

    private void ArrangeSubtreeCore(in LayoutContext ctx, Node node, Rectangle bounds)
    {
        var result = Arrange(in ctx, node, bounds);
        node.Set(new LayoutBoxComponent(bounds, result.ContentBounds));

        var i = 0;
        foreach (var child in node.Children)
        {
            if (!child.Has<LayoutNodeComponent>())
                continue;
            if (i >= result.Children.Count)
                break;

            var childBounds = result.Children[i].Bounds;
            ArrangeSubtreeCore(in ctx, child, childBounds);
            i++;
        }
    }

    private static bool IsBuiltIn(ILayoutAlgorithm algorithm)
        => algorithm is LinearLayoutAlgorithm or GridLayoutAlgorithm or LeafLayoutAlgorithm;
}

using Tessera.Core.Geometry;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout;

public interface ILayoutAlgorithm
{
    Type LayoutType { get; }
    Size Measure(in LayoutContext ctx, Node node, ILayoutDefinition definition, Size availableSize);
    LayoutResult Arrange(in LayoutContext ctx, Node node, ILayoutDefinition definition, Rectangle bounds);
}

public abstract class LayoutAlgorithmBase<TLayout> : ILayoutAlgorithm
    where TLayout : ILayoutDefinition
{
    public Type LayoutType => typeof(TLayout);

    public Size Measure(in LayoutContext ctx, Node node, ILayoutDefinition definition, Size availableSize)
    {
        if (definition is not TLayout layout)
            throw new ArgumentException($"Invalid layout definition type. Expected {typeof(TLayout)}, got {definition.GetType()}.");

        return Measure(in ctx, node, layout, availableSize);
    }

    public LayoutResult Arrange(in LayoutContext ctx, Node node, ILayoutDefinition definition, Rectangle bounds)
    {
        if (definition is not TLayout layout)
            throw new ArgumentException($"Invalid layout definition type. Expected {typeof(TLayout)}, got {definition.GetType()}.");

        return Arrange(in ctx, node, layout, bounds);
    }

    protected abstract Size Measure(in LayoutContext ctx, Node node, TLayout layout, Size availableSize);
    protected abstract LayoutResult Arrange(in LayoutContext ctx, Node node, TLayout layout, Rectangle bounds);
}


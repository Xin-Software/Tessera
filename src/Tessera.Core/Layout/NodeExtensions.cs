using Tessera.Core.Nodes;

namespace Tessera.Core.Layout;

/// <summary>
/// Convenience extension methods for attaching layout components to nodes.
/// Kept out of <see cref="Node"/> itself to keep nodes subsystem-agnostic.
/// </summary>
public static class NodeLayoutExtensions
{
    public static void SetLayoutElement(this Node node, ILayoutElement element, ILayoutDefinition definition)
        => node.Set(new LayoutNodeComponent(element, definition));

    public static void UpdateLayoutDefinition(this Node node, ILayoutDefinition definition)
    {
        if (!node.TryGet<LayoutNodeComponent>(out var layoutNode))
            throw new InvalidOperationException($"Node {node.Id} is missing {nameof(LayoutNodeComponent)}. Use {nameof(SetLayoutElement)} to attach layout information.");

        node.Set(layoutNode with { Layout = definition });
    }

    public static void UpdateLayoutElement(this Node node, ILayoutElement element)
    {
        if (!node.TryGet<LayoutNodeComponent>(out var layoutNode))
            throw new InvalidOperationException($"Node {node.Id} is missing {nameof(LayoutNodeComponent)}. Use {nameof(SetLayoutElement)} to attach layout information.");

        node.Set(layoutNode with { Element = element });
    }

    public static bool TryGetLayoutBox(this Node node, out LayoutBoxComponent layoutBox)
        => node.TryGet(out layoutBox);
}

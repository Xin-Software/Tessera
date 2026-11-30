using Tessera.Core.Nodes;
using Tessera.Core.Rendering.NodeProperties;

namespace Tessera.Core.Rendering;

public static class RenderingExtensions
{
    /// <summary>
    /// Creates a node and attaches the default rendering components.
    /// Useful for consumers that use <see cref="NodeGraph"/> directly (without <see cref="RenderTree"/>).
    /// </summary>
    public static Node CreateRenderableNode(this NodeGraph graph)
    {
        if (graph == null)
            throw new ArgumentNullException(nameof(graph));

        var node = graph.Create();
        node.AddDefaultRenderComponents();
        return node;
    }

    /// <summary>
    /// Attaches default rendering components to an existing node.
    /// </summary>
    public static void AddDefaultRenderComponents(this Node node)
    {
        node.Set(NodeRenderComponent.Default);

        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(RenderProps.Default));
        node.Set(new ZIndexComponent(Value: 0));
    }

    /// <summary>
    /// Creates a new renderable node and adds it as a child of <paramref name="parent"/>.
    /// </summary>
    public static Node AddRenderableChild(this Node parent)
    {
        // Create in the same world as the parent.
        var child = parent.World.Create();
        child.AddDefaultRenderComponents();
        parent.AddChild(child);
        return child;
    }
}

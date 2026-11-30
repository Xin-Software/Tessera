using Tessera.Core.Nodes;

namespace Tessera.Core.Rendering;

/// <summary>
/// A renderable unit above <see cref="NodeGraph"/>.
/// A <see cref="RenderTree"/> always has exactly one root node.
/// </summary>
public sealed class RenderTree
{
    public NodeGraph Graph { get; }

    public Node Root { get; }

    /// <summary>
    /// Orders this graph relative to other graphs in a scene.
    /// Higher values are rendered above lower values.
    /// </summary>
    public int ZIndex { get; set; }

    public RenderTree(NodeGraph graph, Node root, int zIndex = 0)
    {
        Graph = graph ?? throw new ArgumentNullException(nameof(graph));
        Root = root;
        ZIndex = zIndex;

        if (root.IsNone)
            throw new ArgumentException("Root cannot be None.", nameof(root));

        // Root must belong to graph.
        if (!ReferenceEquals(graph.World, root.World))
            throw new ArgumentException("Root does not belong to the provided NodeGraph.", nameof(root));

        if (!root.Parent.IsNone)
            throw new ArgumentException("Root must not have a parent.", nameof(root));
    }

    public static RenderTree Create(int zIndex = 0)
    {
        var graph = new NodeGraph();
        var root = graph.CreateRenderableNode();
        return new RenderTree(graph, root, zIndex);
    }

    public Node CreateNode()
    {
        return Graph.CreateRenderableNode();
    }

    public void Destroy(Node node) => Graph.Destroy(node);

}

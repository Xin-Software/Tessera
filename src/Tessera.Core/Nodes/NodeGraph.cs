namespace Tessera.Core.Nodes;

/// <summary>
/// Public owner for the retained node tree.
///
/// <para>
/// Systems should generally accept and return <see cref="Node"/> values.
/// <see cref="NodeGraph"/> is responsible for node creation and lifetime.
/// </para>
///
/// <para>
/// The underlying storage (<see cref="NodeWorld"/>) is intentionally kept as an implementation detail.
/// </para>
/// </summary>
public sealed class NodeGraph
{
    private readonly NodeWorld _world = new();

    internal NodeWorld World => _world;

    public int NodeCount => _world.NodeCount;

    public Node Create() => _world.Create();

    public Node Get(NodeId id) => _world.GetNode(id);

    public void Destroy(Node node)
    {
        if (node.IsNone)
            return;

        if (!ReferenceEquals(_world, node.World))
            throw new InvalidOperationException("Node does not belong to this NodeGraph.");

        _world.DestroyNode(node.Id);
    }

    public IEnumerable<Node> EnumerateNodesWith<T>() where T : notnull
    {
        foreach (var id in _world.EnumerateNodesWith<T>())
            yield return _world.GetNode(id);
    }

    public IEnumerable<Node> EnumerateNodesWith<T1, T2>()
        where T1 : notnull
        where T2 : notnull
    {
        foreach (var id in _world.EnumerateNodesWith<T1, T2>())
            yield return _world.GetNode(id);
    }
}

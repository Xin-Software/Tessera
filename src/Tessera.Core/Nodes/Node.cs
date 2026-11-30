namespace Tessera.Core.Nodes;

/// <summary>
/// Small ergonomic facade over <see cref="NodeWorld"/> + <see cref="NodeId"/>.
///
/// This is intentionally a lightweight value type: it does not own the node;
/// it simply provides a convenient API surface for working with nodes.
/// </summary>
public readonly struct Node : IEquatable<Node>
{
    private readonly NodeWorld? _world;

    internal NodeWorld World
        => _world ?? throw new InvalidOperationException("Node has no world.");

    public NodeId Id { get; }

    public bool IsNone => _world is null || Id.IsNone;

    public bool IsAlive => _world is not null && _world.IsAlive(Id);

    internal Node(NodeWorld world, NodeId id)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        Id = id;
    }

    public Node Parent
    {
        get
        {
            RequireAlive();
            var parentId = World.GetParent(Id);
            return parentId.IsNone ? default : new Node(World, parentId);
        }
    }

    public IEnumerable<Node> Children
    {
        get
        {
            RequireAlive();
            foreach (var childId in World.EnumerateChildren(Id))
                yield return new Node(World, childId);
        }
    }

    public void AddChild(Node child)
    {
        RequireAlive();
        child.RequireAlive();
        RequireSameWorld(child);
        World.AddChild(Id, child.Id);
    }

    public void DetachFromParent()
    {
        RequireAlive();
        World.DetachFromParent(Id);
    }

    // Components

    public void Set<T>(T component) where T : notnull
    {
        RequireAlive();
        World.SetComponent(Id, component);
    }

    public bool TryGet<T>(out T component) where T : notnull
    {
        RequireAlive();
        return World.TryGetComponent(Id, out component);
    }

    public T Get<T>() where T : notnull
    {
        RequireAlive();
        return World.GetComponent<T>(Id);
    }

    public bool Has<T>() where T : notnull
    {
        RequireAlive();
        return World.HasComponent<T>(Id);
    }

    public bool Remove<T>() where T : notnull
    {
        RequireAlive();
        return World.RemoveComponent<T>(Id);
    }

    private void RequireAlive()
    {
        if (!IsAlive)
            throw new InvalidOperationException($"Node is not alive: {Id}");
    }

    private void RequireSameWorld(Node other)
    {
        if (!ReferenceEquals(_world, other._world))
            throw new InvalidOperationException("Nodes belong to different NodeWorld instances.");
    }

    public bool Equals(Node other)
        => ReferenceEquals(_world, other._world) && Id.Equals(other.Id);

    public override bool Equals(object? obj)
        => obj is Node other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(_world, Id);

    public static bool operator ==(Node left, Node right) => left.Equals(right);

    public static bool operator !=(Node left, Node right) => !left.Equals(right);

    public override string ToString()
        => _world is null ? "Node(None)" : $"Node({Id})";
}

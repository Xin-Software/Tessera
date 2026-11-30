namespace Tessera.Core.Nodes;

/// <summary>
/// Retained tree of nodes with ECS-style component storage.
///
/// Design goals (first pass):
/// - Stable identity via <see cref="NodeId"/>
/// - Cheap tree traversal (parent/firstChild/nextSibling)
/// - Components stored per-type (no per-node dictionaries)
///
/// This is a foundational scaffold; systems (layout/style/interactivity) can build on it.
/// </summary>
internal sealed class NodeWorld
{
    private struct NodeData
    {
        public int Parent;
        public int FirstChild;
        public int NextSibling;
        public int PrevSibling;
        public bool Alive;
    }

    private readonly List<NodeData> _nodes = new();
    private readonly List<int> _generations = new();
    private readonly Stack<int> _freeList = new();

    private readonly Dictionary<Type, IComponentStore> _stores = new();

    public NodeWorld()
    {
    }

    public int NodeCount => _nodes.Count;

    public NodeId CreateNode()
    {
        int index;
        if (_freeList.Count > 0)
        {
            index = _freeList.Pop();
            var data = _nodes[index];
            data.Alive = true;
            data.Parent = -1;
            data.FirstChild = -1;
            data.NextSibling = -1;
            data.PrevSibling = -1;
            _nodes[index] = data;
        }
        else
        {
            index = _nodes.Count;
            _nodes.Add(new NodeData
            {
                Alive = true,
                Parent = -1,
                FirstChild = -1,
                NextSibling = -1,
                PrevSibling = -1
            });
            _generations.Add(0);
        }

        return new NodeId(index, _generations[index]);
    }

    public Node Create()
        => new(this, CreateNode());

    public Node GetNode(NodeId id)
    {
        RequireAlive(id);
        return new Node(this, id);
    }

    public bool IsAlive(NodeId id)
    {
        if (id.IsNone)
            return false;
        if ((uint)id.Index >= (uint)_nodes.Count)
            return false;
        if (_generations[id.Index] != id.Generation)
            return false;
        return _nodes[id.Index].Alive;
    }

    public void DestroyNode(NodeId id)
    {
        RequireAlive(id);

        // Detach from parent/siblings first.
        DetachFromParent(id);

        // Clear children (they become orphans, but remain alive).
        var idx = id.Index;
        var child = _nodes[idx].FirstChild;
        while (child != -1)
        {
            var next = _nodes[child].NextSibling;
            var cd = _nodes[child];
            cd.Parent = -1;
            cd.PrevSibling = -1;
            cd.NextSibling = -1;
            _nodes[child] = cd;
            child = next;
        }

        var data = _nodes[idx];
        data.Alive = false;
        data.Parent = -1;
        data.FirstChild = -1;
        data.NextSibling = -1;
        data.PrevSibling = -1;
        _nodes[idx] = data;

        // Remove all components for this node.
        foreach (var store in _stores.Values)
            store.Remove(idx);

        // Bump generation so stale NodeIds are rejected.
        _generations[idx]++;
        _freeList.Push(idx);
    }

    public NodeId GetParent(NodeId id)
    {
        RequireAlive(id);
        var p = _nodes[id.Index].Parent;
        return p < 0 ? NodeId.None : new NodeId(p, _generations[p]);
    }

    public IEnumerable<NodeId> EnumerateChildren(NodeId parent)
    {
        RequireAlive(parent);
        var child = _nodes[parent.Index].FirstChild;
        while (child != -1)
        {
            var next = _nodes[child].NextSibling;
            if (_nodes[child].Alive)
                yield return new NodeId(child, _generations[child]);
            child = next;
        }
    }

    public void AddChild(NodeId parent, NodeId child)
    {
        RequireAlive(parent);
        RequireAlive(child);
        if (parent.Index == child.Index)
            throw new ArgumentException("A node cannot be a child of itself.", nameof(child));

        // Prevent cycles: parent cannot be inside child's subtree.
        for (var p = parent; !p.IsNone; p = GetParent(p))
        {
            if (p.Index == child.Index)
                throw new InvalidOperationException("Cannot create cycles in the node tree.");
        }

        DetachFromParent(child);

        var parentIdx = parent.Index;
        var childIdx = child.Index;

        var parentData = _nodes[parentIdx];
        var first = parentData.FirstChild;

        // Insert at front (stable + cheap).
        var childData = _nodes[childIdx];
        childData.Parent = parentIdx;
        childData.PrevSibling = -1;
        childData.NextSibling = first;
        _nodes[childIdx] = childData;

        if (first != -1)
        {
            var firstData = _nodes[first];
            firstData.PrevSibling = childIdx;
            _nodes[first] = firstData;
        }

        parentData.FirstChild = childIdx;
        _nodes[parentIdx] = parentData;
    }

    public void DetachFromParent(NodeId node)
    {
        if (!IsAlive(node))
            return;

        var idx = node.Index;
        var data = _nodes[idx];
        var parent = data.Parent;
        if (parent == -1)
            return;

        var prev = data.PrevSibling;
        var next = data.NextSibling;

        if (prev != -1)
        {
            var prevData = _nodes[prev];
            prevData.NextSibling = next;
            _nodes[prev] = prevData;
        }
        else
        {
            // node was the first child
            var parentData = _nodes[parent];
            parentData.FirstChild = next;
            _nodes[parent] = parentData;
        }

        if (next != -1)
        {
            var nextData = _nodes[next];
            nextData.PrevSibling = prev;
            _nodes[next] = nextData;
        }

        data.Parent = -1;
        data.PrevSibling = -1;
        data.NextSibling = -1;
        _nodes[idx] = data;
    }

    // Components

    public void SetComponent<T>(NodeId node, T component)
        where T : notnull
    {
        RequireAlive(node);
        if (component is null)
            throw new ArgumentNullException(nameof(component));

        var store = GetOrCreateStore<T>();
        store.Set(node.Index, component);
    }

    public bool TryGetComponent<T>(NodeId node, out T component)
        where T : notnull
    {
        RequireAlive(node);

        if (_stores.TryGetValue(typeof(T), out var raw) && raw is ComponentStore<T> store)
            return store.TryGet(node.Index, out component);

        component = default!;
        return false;
    }

    public T GetComponent<T>(NodeId node)
        where T : notnull
    {
        if (TryGetComponent<T>(node, out var component))
            return component;

        throw new InvalidOperationException($"Node {node} does not have component {typeof(T).Name}.");
    }

    public bool HasComponent<T>(NodeId node)
        where T : notnull
    {
        RequireAlive(node);
        return _stores.TryGetValue(typeof(T), out var raw) && raw.Has(node.Index);
    }

    public bool RemoveComponent<T>(NodeId node)
        where T : notnull
    {
        RequireAlive(node);
        if (!_stores.TryGetValue(typeof(T), out var raw))
            return false;

        return raw.Remove(node.Index);
    }

    /// <summary>
    /// Enumerates all alive nodes that currently have component <typeparamref name="T"/>.
    /// </summary>
    public IEnumerable<NodeId> EnumerateNodesWith<T>() where T : notnull
    {
        if (!_stores.TryGetValue(typeof(T), out var raw) || raw is not ComponentStore<T> store)
            yield break;

        foreach (var index in store.EnumerateIndices())
        {
            if ((uint)index >= (uint)_nodes.Count)
                continue;
            if (!_nodes[index].Alive)
                continue;

            yield return new NodeId(index, _generations[index]);
        }
    }

    /// <summary>
    /// Enumerates all alive nodes that currently have both components <typeparamref name="T1"/> and <typeparamref name="T2"/>.
    /// </summary>
    public IEnumerable<NodeId> EnumerateNodesWith<T1, T2>()
        where T1 : notnull
        where T2 : notnull
    {
        if (!_stores.TryGetValue(typeof(T1), out var rawA) || rawA is not ComponentStore<T1> a)
            yield break;
        if (!_stores.TryGetValue(typeof(T2), out var rawB) || rawB is not ComponentStore<T2> b)
            yield break;

        // Iterate the smaller store and probe the other.
        if (a.Count <= b.Count)
        {
            foreach (var index in a.EnumerateIndices())
            {
                if (!b.Has(index))
                    continue;
                if ((uint)index >= (uint)_nodes.Count)
                    continue;
                if (!_nodes[index].Alive)
                    continue;

                yield return new NodeId(index, _generations[index]);
            }
        }
        else
        {
            foreach (var index in b.EnumerateIndices())
            {
                if (!a.Has(index))
                    continue;
                if ((uint)index >= (uint)_nodes.Count)
                    continue;
                if (!_nodes[index].Alive)
                    continue;

                yield return new NodeId(index, _generations[index]);
            }
        }
    }

    private ComponentStore<T> GetOrCreateStore<T>() where T : notnull
    {
        var t = typeof(T);
        if (_stores.TryGetValue(t, out var existing))
            return (ComponentStore<T>)existing;

        var store = new ComponentStore<T>();
        _stores.Add(t, store);
        return store;
    }

    private void RequireAlive(NodeId id)
    {
        if (!IsAlive(id))
            throw new InvalidOperationException($"Node is not alive: {id}");
    }

    private interface IComponentStore
    {
        bool Has(int index);
        bool Remove(int index);
    }

    private sealed class ComponentStore<T> : IComponentStore where T : notnull
    {
        private readonly Dictionary<int, T> _components = new();

        public int Count => _components.Count;

        public void Set(int index, T component)
            => _components[index] = component;

        public bool TryGet(int index, out T component)
            => _components.TryGetValue(index, out component!);

        public bool Has(int index)
            => _components.ContainsKey(index);

        public bool Remove(int index)
            => _components.Remove(index);

        public IEnumerable<int> EnumerateIndices()
        {
            // Dictionary key enumeration is stable enough for system iteration.
            foreach (var key in _components.Keys)
                yield return key;
        }

        bool IComponentStore.Has(int index) => Has(index);

        bool IComponentStore.Remove(int index) => Remove(index);
    }

}

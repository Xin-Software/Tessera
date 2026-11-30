using Tessera.Core.Nodes;
using System.Linq;
using Xunit;

namespace Tessera.Core.Tests.Nodes;

public sealed class NodeGraphTests
{
    private sealed record class Name(string Value);
    private sealed record class Tag(string Value);

    [Fact]
    public void Create_ReturnsAliveNode()
    {
        var graph = new NodeGraph();
        var n = graph.Create();

        Assert.True(n.IsAlive);
        Assert.False(n.IsNone);
    }

    [Fact]
    public void Destroy_InvalidatesGeneration()
    {
        var graph = new NodeGraph();
        var n1 = graph.Create();
        var id1 = n1.Id;

        graph.Destroy(n1);

        Assert.False(n1.IsAlive);

        var n2 = graph.Create();
        var id2 = n2.Id;

        Assert.True(n2.IsAlive);

        // Reuse is allowed, but generation should differ if it reuses the same slot.
        if (id1.Index == id2.Index)
        {
            Assert.NotEqual(id1.Generation, id2.Generation);
        }
    }

    [Fact]
    public void AddChild_SetsParentAndEnumerates()
    {
        var graph = new NodeGraph();
        var parent = graph.Create();
        var childA = graph.Create();
        var childB = graph.Create();

        parent.AddChild(childA);
        parent.AddChild(childB);

        Assert.Equal(parent, childA.Parent);
        Assert.Equal(parent, childB.Parent);

        // Insert-at-front means B then A.
        var children = parent.Children.Select(static c => c.Id).ToArray();
        Assert.Equal(2, children.Length);
        Assert.Equal(childB.Id, children[0]);
        Assert.Equal(childA.Id, children[1]);
    }

    [Fact]
    public void DetachFromParent_RemovesFromEnumeration()
    {
        var graph = new NodeGraph();
        var parent = graph.Create();
        var child = graph.Create();

        parent.AddChild(child);
        Assert.Single(parent.Children);

        child.DetachFromParent();

        Assert.Empty(parent.Children);
        Assert.True(child.Parent.IsNone);
    }

    [Fact]
    public void Components_CanSetGetHasRemove()
    {
        var graph = new NodeGraph();
        var n = graph.Create();

        Assert.False(n.Has<Name>());
        Assert.False(n.TryGet<Name>(out _));

        n.Set(new Name("root"));

        Assert.True(n.Has<Name>());
        Assert.True(n.TryGet<Name>(out var name));
        Assert.Equal("root", name.Value);

        var removed = n.Remove<Name>();
        Assert.True(removed);
        Assert.False(n.Has<Name>());
    }

    [Fact]
    public void EnumerateNodesWith_ReturnsNodesHavingComponent()
    {
        var graph = new NodeGraph();
        var a = graph.Create();
        var b = graph.Create();
        var c = graph.Create();

        a.Set(new Name("a"));
        c.Set(new Name("c"));

        var nodes = graph.EnumerateNodesWith<Name>().Select(static n => n.Id).ToArray();
        Assert.Equal(2, nodes.Length);
        Assert.Contains(a.Id, nodes);
        Assert.Contains(c.Id, nodes);
        Assert.DoesNotContain(b.Id, nodes);
    }

    [Fact]
    public void EnumerateNodesWith_TwoComponents_ReturnsIntersection()
    {
        var graph = new NodeGraph();
        var a = graph.Create();
        var b = graph.Create();
        var c = graph.Create();

        a.Set(new Name("a"));
        a.Set(new Tag("t"));

        b.Set(new Name("b"));

        c.Set(new Tag("t"));

        var nodes = graph.EnumerateNodesWith<Name, Tag>().Select(static n => n.Id).ToArray();
        Assert.Single(nodes);
        Assert.Equal(a.Id, nodes[0]);
    }

    [Fact]
    public void EnumerateNodesWith_DoesNotReturnDestroyedNodes()
    {
        var graph = new NodeGraph();
        var a = graph.Create();
        a.Set(new Name("a"));

        graph.Destroy(a);

        Assert.Empty(graph.EnumerateNodesWith<Name>());
        Assert.Empty(graph.EnumerateNodesWith<Name, Tag>());
    }

    [Fact]
    public void NodeFacade_CanManipulateTreeAndComponents()
    {
        var graph = new NodeGraph();
        var parent = graph.Create();
        var child = graph.Create();

        parent.Set(new Name("p"));
        child.Set(new Name("c"));

        parent.AddChild(child);

        Assert.Equal(parent, child.Parent);
        Assert.Single(parent.Children);
        Assert.Equal("p", parent.Get<Name>().Value);
        Assert.True(child.Has<Name>());

        child.DetachFromParent();
        Assert.True(child.Parent.IsNone);
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void NodeFacade_RejectsCrossGraphOperations()
    {
        var a = new NodeGraph();
        var b = new NodeGraph();

        var parent = a.Create();
        var child = b.Create();

        Assert.Throws<InvalidOperationException>(() => parent.AddChild(child));
    }
}

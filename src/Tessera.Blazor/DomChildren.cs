using AngleSharp.Dom;

namespace Tessera.Blazor;

// A component or a markup frame occupies one Blazor sibling slot but can own zero
// or more DOM siblings. Comment boundaries keep that slot addressable even when empty.
internal sealed class DomChildren(IElement parent, INode? end = null)
{
    private sealed record Slot(INode First, INode Last, DomChildren? Children);

    private readonly List<Slot> _slots = [];
    public IElement Parent => parent;
    public INode Node(int index) => _slots[index].First;
    public DomChildren Children(int index) => _slots[index].Children!;

    public void Insert(int index, INode node)
    {
        parent.InsertBefore(node, Before(index));
        _slots.Insert(index, new(node, node, node is IElement el ? new(el) : null));
    }

    public DomChildren InsertRange(int index)
    {
        var before = Before(index);
        var first = parent.Owner!.CreateComment("");
        var last = parent.Owner.CreateComment("");
        parent.InsertBefore(first, before);
        parent.InsertBefore(last, before);
        var children = new DomChildren(parent, last);
        _slots.Insert(index, new(first, last, children));
        return children;
    }

    public void InsertMarkup(int index, string markup)
    {
        var range = InsertRange(index);
        var fragment = parent.Owner!.CreateElement(parent.LocalName);
        fragment.InnerHtml = markup;
        while (fragment.FirstChild is { } child)
            parent.InsertBefore(child, range.Before(0));
    }

    public void Remove(int index)
    {
        foreach (var node in Nodes(_slots[index])) parent.RemoveChild(node);
        _slots.RemoveAt(index);
    }

    public void Permute(List<(int From, int To)> moves)
    {
        var previous = _slots.ToArray();
        foreach (var (from, to) in moves) _slots[to] = previous[from];
        INode? next = end;
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var slot = _slots[i];
            if (slot.Last.NextSibling != next)
                foreach (var node in Nodes(slot)) parent.InsertBefore(node, next);
            next = slot.First;
        }
    }

    private INode? Before(int index) => index == _slots.Count ? end : Node(index);

    private static IEnumerable<INode> Nodes(Slot slot)
    {
        for (var node = slot.First; ;)
        {
            var next = node.NextSibling;
            yield return node;
            if (node == slot.Last) yield break;
            node = next!;
        }
    }
}

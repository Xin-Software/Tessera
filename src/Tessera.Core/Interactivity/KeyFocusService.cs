using Tessera.Core.Nodes;

namespace Tessera.Core.Interactivity;

/// <summary>
/// Minimal focus tracker for key/input routing. Consumers set/clear; dispatcher reads.
/// </summary>
public sealed class KeyFocusService
{
    private Node _focused;

    public Node Focused => _focused;

    public void Set(Node node)
    {
        _focused = node;
    }

    public void Clear()
    {
        _focused = default;
    }
}

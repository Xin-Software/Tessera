namespace Tessera.Core.Nodes;

/// <summary>
/// Stable node identifier. Uses an index + generation to guard against use-after-free.
/// </summary>
public readonly record struct NodeId(int Index, int Generation)
{
    public static readonly NodeId None = new(-1, -1);

    public bool IsNone => Index < 0;

    public override string ToString()
        => IsNone ? "NodeId.None" : $"NodeId({Index}, gen {Generation})";
}

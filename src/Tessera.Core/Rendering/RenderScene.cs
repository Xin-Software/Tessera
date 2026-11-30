namespace Tessera.Core.Rendering;

/// <summary>
/// A collection of render trees to be composited together.
/// </summary>
public sealed class RenderScene
{
    private readonly List<RenderTree> _trees = new();

    public IReadOnlyList<RenderTree> Trees => _trees;

    public void Add(RenderTree tree)
    {
        if (tree == null)
            throw new ArgumentNullException(nameof(tree));

        _trees.Add(tree);
    }

    public bool Remove(RenderTree tree)
        => _trees.Remove(tree);
}

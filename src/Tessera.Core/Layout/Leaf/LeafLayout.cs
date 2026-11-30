namespace Tessera.Core.Layout.Leaf;

/// <summary>
/// Layout definition for leaf nodes.
/// A leaf does not arrange child nodes; it measures via <see cref="ILayoutElement.Measure"/>.
/// </summary>
public sealed record class LeafLayout : ILayoutDefinition
{
    public static LeafLayout Instance { get; } = new();

    private LeafLayout()
    {
    }
}
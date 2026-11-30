using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Result of the arrange phase of layout.
/// Contains positioned children and metadata about the layout.
/// </summary>
public sealed class LayoutResult
{
    /// <summary>
    /// The positioned children after layout.
    /// </summary>
    public required IReadOnlyList<PositionedBox> Children { get; init; }
    
    /// <summary>
    /// The content area bounds (area inside padding and border).
    /// This is where child content is positioned.
    /// </summary>
    public Rectangle ContentBounds { get; init; }
    
    /// <summary>
    /// The total size consumed by this layout (including margins).
    /// </summary>
    public Size TotalSize { get; init; }
}

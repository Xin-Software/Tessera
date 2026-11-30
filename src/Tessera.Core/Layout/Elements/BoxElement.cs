using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Basic layout element with no intrinsic size (defaults to 0x0).
/// Useful for containers and decorative nodes.
/// </summary>
public sealed class BoxElement : ILayoutElement
{
    public Size Measure(BoxConstraints constraints)
        => Size.Empty;
}

using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Layout element with a fixed intrinsic content size (clamped to constraints).
/// </summary>
public sealed class FixedSizeElement : ILayoutElement
{
    public Size ContentSize { get; }

    public FixedSizeElement(int width, int height)
        : this(new Size(width, height))
    {
    }

    public FixedSizeElement(Size contentSize)
    {
        ContentSize = contentSize;
    }

    public Size Measure(BoxConstraints constraints)
    {
        var (w, h) = constraints.Constrain(ContentSize.Width, ContentSize.Height);
        return new Size(w, h);
    }
}

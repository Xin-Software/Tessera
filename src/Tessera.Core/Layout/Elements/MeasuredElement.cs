using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Layout element whose intrinsic size is provided by a delegate.
/// </summary>
public sealed class MeasuredElement : ILayoutElement
{
    private readonly Func<BoxConstraints, Size> _measure;

    public MeasuredElement(Func<BoxConstraints, Size> measure)
    {
        _measure = measure ?? throw new ArgumentNullException(nameof(measure));
    }

    public Size Measure(BoxConstraints constraints)
    {
        var desired = _measure(constraints);
        var (w, h) = constraints.Constrain(desired.Width, desired.Height);
        return new Size(w, h);
    }
}

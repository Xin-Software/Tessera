using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Represents a child element that can participate in layout.
/// Children provide measurement information and box model properties.
/// </summary>
public interface ILayoutElement
{
    Size Measure(BoxConstraints constraints);
}

using Tessera.Core.Nodes;
using Tessera.Core.Values;

namespace Tessera.Core.Layout;

public readonly record struct LayoutContext(
    LayoutEngine Engine,
    IUnitConverter UnitConverter,
    IPropertyResolver PropertyResolver,
    int LayoutPropsContextVersion = 0
)
{
    /// <summary>Measure intrinsic heights for a vertically scrolling document.</summary>
    public bool AllowVerticalOverflow { get; init; }

    internal LayoutMeasurements? Measurements { get; init; }
}

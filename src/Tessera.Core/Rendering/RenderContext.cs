using Tessera.Core.Geometry;
using Tessera.Core.Nodes;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

public readonly record struct RenderContext(
    Rectangle Viewport,
    Rectangle Clip,
    IUnitConverter UnitConverter,
    IPropertyResolver PropertyResolver
);

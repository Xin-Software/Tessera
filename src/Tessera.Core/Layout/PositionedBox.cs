using Tessera.Core.Geometry;

namespace Tessera.Core.Layout;

/// <summary>
/// Represents a child box that has been positioned and sized by the layout algorithm.
/// This is the output of the arrange phase.
/// </summary>
public readonly record struct PositionedBox(
    ILayoutElement Child,
    Rectangle Bounds
);

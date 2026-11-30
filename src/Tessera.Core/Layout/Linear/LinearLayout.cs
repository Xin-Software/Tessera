using Tessera.Core.Values;

namespace Tessera.Core.Layout.Linear;

/// <summary>
/// Defines a linear (single-axis) layout that arranges items in a row or column.
/// Supports wrapping and flexible space distribution.
/// This is the terminal-agnostic foundation for flexbox-style layouts.
/// </summary>
public sealed record class LinearLayout(
    Axis MainAxis,
    Wrap Wrap,
    Alignment CrossAxisAlignment,
    Distribution MainAxisDistribution
) : ILayoutDefinition
{
    public GridGap Gap { get; init; } = GridGap.None;

    /// <summary>
    /// Creates a simple linear layout with default settings (no wrap, stretch cross-axis, start distribution).
    /// </summary>
    public static LinearLayout Simple(Axis axis) => new(
        axis,
        Layout.Wrap.None,
        Alignment.Stretch,
        Distribution.Start
    );
}
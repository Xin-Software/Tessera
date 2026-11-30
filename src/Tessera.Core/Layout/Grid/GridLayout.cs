using Tessera.Core.Values;

namespace Tessera.Core.Layout.Grid;

/// <summary>
/// Defines a two-dimensional grid layout with column and row track templates.
/// This is a terminal-agnostic foundation for grid-based layouts.
/// </summary>
public sealed record class GridLayout(
    GridAxisTemplate Columns,
    GridAxisTemplate Rows
) : ILayoutDefinition
{
    public GridGap Gap { get; init; } = GridGap.None;
}
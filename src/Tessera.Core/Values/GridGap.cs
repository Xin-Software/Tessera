namespace Tessera.Core.Values;

/// <summary>
/// Represents gap values for grid layout (in cells).
/// </summary>
public readonly record struct GridGap
{
    public LengthValue RowGap { get; }
    public LengthValue ColumnGap { get; }

    public GridGap(LengthValue rowGap, LengthValue columnGap)
    {
        RowGap = rowGap;
        ColumnGap = columnGap;
    }

    public static GridGap None => new(LengthValue.FromCells(0), LengthValue.FromCells(0));

    /// <summary>
    /// Creates a GridGap with the same value for both row and column gaps.
    /// </summary>
    public static GridGap All(LengthValue gap) => new(gap, gap);
}

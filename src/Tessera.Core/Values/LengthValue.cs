namespace Tessera.Core.Values;

/// <summary>
/// Represents a single CSS-like length value for layout (cells, percentage, or auto).
/// Percentages are resolved against an available dimension.
/// </summary>
public readonly record struct LengthValue
{
    public LengthUnit Unit { get; }
    public double Value { get; }

    private LengthValue(LengthUnit unit, double value)
    {
        Unit = unit;
        Value = value;
    }

    public static LengthValue Auto => new(LengthUnit.Auto, 0);

    public static LengthValue None => FromCells(0);

    public static LengthValue FromCells(int cells)
        => new(LengthUnit.Cells, Math.Max(0, cells));

    public static LengthValue FromUnits(string unit, double value)
        => new(LengthUnit.Of(unit), Math.Max(0, value));

    public static LengthValue FromPercentage(double percentage)
        => new(LengthUnit.Percentage, Math.Clamp(percentage, 0, 100));

    public bool IsAuto => Unit.IsAuto;

    public int Resolve(int availableDimension, bool isVertical, IUnitConverter unitConverter)
        => Unit.UnitType switch
        {
            UnitType.Auto => Math.Max(0, availableDimension),
            UnitType.Cells => Math.Max(0, (int)Value),
            UnitType.Percentage => Math.Max(0, (int)Math.Round(availableDimension * (Value / 100.0), MidpointRounding.AwayFromZero)),
            UnitType.Unit => Unit.TryGetUnit(out var unit)
                ? Math.Max(0, unitConverter.ConvertToCells(Value, unit, isVertical))
                : throw new InvalidOperationException("LengthValue has Unit type but no unit string."),
            _ => throw new InvalidOperationException("Unsupported LengthUnit type for resolution.")
        };

    public override string ToString()
        => Unit.UnitType switch
        {
            UnitType.Auto => "auto",
            UnitType.Cells => $"{Value} cells",
            UnitType.Percentage => $"{Value}%",
            UnitType.Unit => Unit.TryGetUnit(out var u) ? $"{Value} {u}" : Value.ToString(),
            _ => "unknown"
        };
}


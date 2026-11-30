using System.Diagnostics.CodeAnalysis;

namespace Tessera.Core.Values;

public readonly record struct LengthUnit
{
    private readonly UnitType _unitType;
    private readonly string? _unit;

    private LengthUnit(UnitType unitType, string? unit)
    {
        _unitType = unitType;
        _unit = unit;
    }

    public static LengthUnit Auto => new(UnitType.Auto, null);
    public static LengthUnit Cells => new(UnitType.Cells, null);
    public static LengthUnit Percentage => new(UnitType.Percentage, null);
    public static LengthUnit Of(string unit) => new(UnitType.Unit, unit);

    public UnitType UnitType => _unitType;
    public bool IsAuto => _unitType == UnitType.Auto;
    public bool IsPercentage => _unitType == UnitType.Percentage;
    public bool HasUnit => _unitType == UnitType.Unit;

    public bool TryGetUnit([NotNullWhen(true)] out string? unit)
    {
        if (_unitType == UnitType.Unit && _unit is not null)
        {
            unit = _unit;
            return true;
        }

        unit = null;
        return false;
    }
}

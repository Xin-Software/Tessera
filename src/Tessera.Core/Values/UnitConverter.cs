namespace Tessera.Core.Values;

/// <summary>
/// Converts various units to terminal cell counts.
/// We make the assumption that a cell is a fixed size rectangle, where the height is 2x the width.
/// </summary>
public class UnitConverter : IUnitConverter
{
    private readonly Dictionary<string, IUnitConversion> _conversions = new(StringComparer.OrdinalIgnoreCase);

    public UnitConverter(IEnumerable<IUnitConversion> conversions)
    {
        ArgumentNullException.ThrowIfNull(conversions);

        foreach (var conversion in conversions)
        {
            if (conversion is null)
            {
                throw new ArgumentException("Unit conversions cannot contain null elements.", nameof(conversions));
            }

            if (string.IsNullOrWhiteSpace(conversion.Unit))
            {
                throw new ArgumentException("Unit conversion cannot have null or empty unit string.");
            }

            if (!_conversions.TryAdd(conversion.Unit, conversion))
            {
                throw new ArgumentException($"Duplicate unit conversion for unit '{conversion.Unit}'.");
            }
        }
    }

    public int ConvertToCells(double value, string fromUnit, bool isVertical)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fromUnit);

        if (!_conversions.TryGetValue(fromUnit, out var conversion))
        {
            throw new ArgumentException($"No conversion available for unit '{fromUnit}'.", nameof(fromUnit));
        }

        return conversion.ToCells(value, isVertical);
    }
}

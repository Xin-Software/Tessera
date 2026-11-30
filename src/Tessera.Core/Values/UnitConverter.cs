using Tessera.Core.Values;

namespace Tessera.Core.Values;

/// <summary>
/// Converts various units to terminal cell counts.
/// We make the assumption that a cell is a fixed size rectangle, where the height is 2x the width.
/// </summary>
public class UnitConverter : IUnitConverter
{
    private readonly IEnumerable<IUnitConversion> _conversions;

    public UnitConverter(IEnumerable<IUnitConversion> conversions)
    {
        _conversions = conversions;

        var units = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var conversion in conversions)
        {
            if (string.IsNullOrWhiteSpace(conversion.Unit))
            {
                throw new ArgumentException("Unit conversion cannot have null or empty unit string.");
            }

            if (!units.Add(conversion.Unit))
            {
                throw new ArgumentException($"Duplicate unit conversion for unit '{conversion.Unit}'.");
            }
        }
    }

    public int ConvertToCells(double value, string fromUnit, bool isVertical)
    {
        var conversion = _conversions.FirstOrDefault(c => c.Unit.Equals(fromUnit, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"No conversion available for unit '{fromUnit}'.", nameof(fromUnit));

        return conversion.ToCells(value, isVertical);
    }
}

// public static class UnitConverter
// {
//     // Just some semi-sane defaults for cell sizing from the CSS world
//     public const int DefaultPixelsPerCellX = 8;
//     public const int DefaultPixelsPerCellY = 16;
//     public const double DefaultRootFontSizePx = 16;

//     public static int ToCellsFromPx(double px, bool vertical)
//     {
//         var denom = vertical ? DefaultPixelsPerCellY : DefaultPixelsPerCellX;
//         if (denom <= 0)
//         {
//             denom = 1;
//         }

//         return Math.Max(0, (int)Math.Round(px / denom));
//     }

//     public static int ToCellsFromEm(double em, bool vertical, double fontSizePx = DefaultRootFontSizePx)
//         => ToCellsFromPx(em * fontSizePx, vertical);

//     public static int ToCellsFromRem(double rem, bool vertical, double rootFontSizePx = DefaultRootFontSizePx)
//         => ToCellsFromPx(rem * rootFontSizePx, vertical);
// }

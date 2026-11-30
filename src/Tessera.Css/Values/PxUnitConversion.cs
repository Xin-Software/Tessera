using Tessera.Core.Values;

namespace Tessera.Css.Values;

public class PxUnitConversion : IUnitConversion
{
    public string Unit => "px";

    public int ToCells(double value, bool isVertical)
    {
        // Assuming default pixels per cell as in the commented code in UnitConverter.cs
        var denom = isVertical
            ? CssUnitConversions.DefaultPixelsPerCellY
            : CssUnitConversions.DefaultPixelsPerCellX;
        
        if (denom <= 0)
        {
            denom = 1;
        }

        return Math.Max(0, (int)Math.Round(value / denom));
    }
}
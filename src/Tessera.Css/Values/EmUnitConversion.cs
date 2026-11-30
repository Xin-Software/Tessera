using Tessera.Core.Values;

namespace Tessera.Css.Values;

public class EmUnitConversion : IUnitConversion
{
    public string Unit => "em";

    private readonly PxUnitConversion _pxConverter = new PxUnitConversion();


    public int ToCells(double value, bool isVertical)
    {
        var pixels = value * CssUnitConversions.DefaultRootFontSizePx;
        return _pxConverter.ToCells(pixels, isVertical);
    }
}
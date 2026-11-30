using Tessera.Core.Values;

namespace Tessera.Css.Values;

public class RemUnitConversion : IUnitConversion
{
    public string Unit => "rem";

    private readonly PxUnitConversion _pxConverter = new PxUnitConversion();

    public int ToCells(double value, bool isVertical)
    {
        var pixels = value * CssUnitConversions.DefaultRootFontSizePx;
        return _pxConverter.ToCells(pixels, isVertical);
    }
}
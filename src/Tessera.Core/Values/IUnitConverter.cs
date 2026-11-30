namespace Tessera.Core.Values;

public interface IUnitConverter
{
    int ConvertToCells(double value, string fromUnit, bool isVertical);
}
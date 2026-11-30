namespace Tessera.Core.Values;

public interface IUnitConversion
{
    string Unit { get; }
    int ToCells(double value, bool isVertical);
}
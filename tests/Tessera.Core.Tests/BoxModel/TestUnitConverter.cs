using Tessera.Core.Values;

namespace Tessera.Core.Tests.BoxModel;

internal sealed class TestUnitConverter : IUnitConverter
{
    public int ConvertToCells(double value, string fromUnit, bool isVertical)
        => (int)Math.Round(value);
}

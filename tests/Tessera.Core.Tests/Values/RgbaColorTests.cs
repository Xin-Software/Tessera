using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Values;

public sealed class RgbaColorTests
{
    [Fact]
    public void DefaultAlpha_IsOpaque()
    {
        var c = new RgbaColor(1, 2, 3);
        Assert.Equal((byte)255, c.A);
    }

    [Fact]
    public void Equality_IsValueBased()
    {
        var a = new RgbaColor(1, 2, 3, 4);
        var b = new RgbaColor(1, 2, 3, 4);
        var c = new RgbaColor(1, 2, 3, 5);

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }
}

using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Values;

public sealed class GridGapTests
{
    [Fact]
    public void None_IsZero()
    {
        Assert.Equal(LengthValue.FromCells(0), GridGap.None.RowGap);
        Assert.Equal(LengthValue.FromCells(0), GridGap.None.ColumnGap);
    }

    [Fact]
    public void All_SetsBothGaps()
    {
        var v = LengthValue.FromCells(2);
        var gap = GridGap.All(v);

        Assert.Equal(v, gap.RowGap);
        Assert.Equal(v, gap.ColumnGap);
    }
}

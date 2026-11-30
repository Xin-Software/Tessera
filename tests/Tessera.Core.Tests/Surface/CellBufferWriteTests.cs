using Tessera.Core.Surface;
using Xunit;

namespace Tessera.Core.Tests.Surface;

public sealed class CellBufferWriteTests
{
    [Fact]
    public void Write_HandlesUnicodeSurrogatePairs()
    {
        var buffer = new CellBuffer(width: 4, height: 1);

        // 😀 is U+1F600 (surrogate pair in UTF-16)
        buffer.Write(0, 0, "😀X", fg: null, bg: null);

        Assert.Equal("😀", buffer[0, 0].Rune.ToString());
        Assert.Equal('X', (char)buffer[1, 0].Rune.Value);
    }

    [Fact]
    public void Write_StopsAtNewlineAsFailsafe()
    {
        var buffer = new CellBuffer(width: 10, height: 1);

        buffer.Write(0, 0, "A\nB", fg: null, bg: null);

        Assert.Equal('A', (char)buffer[0, 0].Rune.Value);
        // Cell after A should remain empty because we stop at newline.
        Assert.Equal(' ', (char)buffer[1, 0].Rune.Value);
    }

    [Fact]
    public void Write_ReplacesTabWithSpaceAsFailsafe()
    {
        var buffer = new CellBuffer(width: 10, height: 1);

        buffer.Write(0, 0, "A\tB", fg: null, bg: null);

        Assert.Equal('A', (char)buffer[0, 0].Rune.Value);
        Assert.Equal(' ', (char)buffer[1, 0].Rune.Value);
        Assert.Equal('B', (char)buffer[2, 0].Rune.Value);
    }

    [Fact]
    public void Write_ReplacesEscapeWithSpaceAsFailsafe()
    {
        var buffer = new CellBuffer(width: 10, height: 1);

        buffer.Write(0, 0, "A\u001bB", fg: null, bg: null);

        Assert.Equal('A', (char)buffer[0, 0].Rune.Value);
        Assert.Equal(' ', (char)buffer[1, 0].Rune.Value);
        Assert.Equal('B', (char)buffer[2, 0].Rune.Value);
    }

    [Fact]
    public void Blit_SkipsNoChangeCells()
    {
        var dest = new CellBuffer(width: 2, height: 1);
        dest[0, 0] = new Cell(new System.Text.Rune('A'), foreground: null, background: null);
        dest[1, 0] = new Cell(new System.Text.Rune('B'), foreground: null, background: null);

        var src = CellBuffer.CreateNoChangeBuffer(width: 2, height: 1);
        src[1, 0] = new Cell(new System.Text.Rune('X'), foreground: null, background: null);

        dest.Blit(src, destX: 0, destY: 0);

        Assert.Equal('A', (char)dest[0, 0].Rune.Value); // unchanged due to NoChange
        Assert.Equal('X', (char)dest[1, 0].Rune.Value); // overwritten
    }
}

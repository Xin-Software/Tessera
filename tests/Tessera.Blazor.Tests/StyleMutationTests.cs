using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Blazor.Tests;

public sealed class StyleMutationTests
{
    [Fact]
    public async Task StyleFollowsRazorSiblingInsertionAndRemoval()
    {
        await using var session = await TesseraBlazorSession.OpenAsync<StyleMutationFixture>(20, 5);
        var blue = new RgbaColor(0, 0, 255);
        var red = new RgbaColor(255, 0, 0);

        Assert.Equal(blue, LabelColor(await session.RenderAsync()));
        Assert.Equal(blue, LabelColor(await session.RenderAsync()));
        Assert.Equal(blue, LabelColor(await session.RenderAsync()));

        var enter = new KeyPressEvent(ConsoleKey.Enter, '\r', 0);
        Assert.True(await session.HandleKeyAsync(enter));
        Assert.Equal(red, LabelColor(Assert.IsType<CellBuffer>(await session.RenderIfDueAsync())));

        Assert.True(await session.HandleKeyAsync(enter));
        Assert.Equal(blue, LabelColor(Assert.IsType<CellBuffer>(await session.RenderIfDueAsync())));
    }

    private static RgbaColor? LabelColor(CellBuffer frame)
    {
        for (int row = 0; row < frame.Height; row++)
        {
            for (int column = 0; column < frame.Width; column++)
            {
                var cell = frame[column, row];
                if (cell.Rune.Value == 'L')
                    return cell.Foreground;
            }
        }

        throw new InvalidOperationException("The frame does not show the label.");
    }
}

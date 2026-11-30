using System.Text;

namespace Tessera.Blazor.Tests;

internal static class ScreenReader
{
    internal static async Task<string> Screen(TesseraBlazorSession session)
    {
        var frame = await session.RenderAsync();
        var text = new StringBuilder();
        for (var y = 0; y < frame.Height; y++)
        {
            for (var x = 0; x < frame.Width; x++) text.Append(frame[x, y].Rune.ToString());
            text.AppendLine();
        }
        return text.ToString();
    }
}

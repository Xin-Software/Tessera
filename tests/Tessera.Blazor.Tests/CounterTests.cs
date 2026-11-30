using Tessera.Core.Interactivity.Events;
using Tessera.Examples.BlazorCounter;
using Xunit;
using static Tessera.Blazor.Tests.ScreenReader;

namespace Tessera.Blazor.Tests;

public sealed class CounterTests
{
    [Fact]
    public async Task ButtonsChangeAndResetCountThroughKeyboardInput()
    {
        await using var app = await TesseraBlazorSession.OpenAsync<Counter>(48, 12);
        Assert.Contains("Count: 0", await Screen(app));
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("Count: 1", await Screen(app));
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Spacebar, ' ');
        Assert.Contains("Count: 0", await Screen(app));
        await Key(app, ConsoleKey.Spacebar, ' ');
        Assert.Contains("Count: -1", await Screen(app));
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("Count: 0", await Screen(app));
        await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', ConsoleModifiers.Shift));
        await Key(app, ConsoleKey.Enter, '\r');
        Assert.Contains("Count: -1", await Screen(app));
        await app.ResizeAsync(40, 10);
        var resized = await Screen(app);
        Assert.Contains("Count: -1", resized);
        Assert.Contains("Reset", resized);
    }

    private static Task<bool> Key(TesseraBlazorSession app, ConsoleKey key, char character = '\0') =>
        app.HandleKeyAsync(new KeyPressEvent(key, character, 0));


}

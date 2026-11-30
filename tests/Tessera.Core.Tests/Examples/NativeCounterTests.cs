using Tessera.Core.Interactivity.Events;
using Tessera.Examples.NativeCounter;
using Xunit;

namespace Tessera.Core.Tests.Examples;

public class NativeCounterTests
{
    [Fact]
    public async Task Keyboard_actions_update_the_rendered_counter()
    {
        var app = new CounterApp();
        Assert.Contains("Value: 0", app.Render(80, 24).ToString());

        await app.SendAsync(new KeyPressEvent(ConsoleKey.Enter, '\r', 0));
        Assert.Contains("Value: 1", app.Render(80, 24).ToString());

        await app.SendAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        await app.SendAsync(new KeyPressEvent(ConsoleKey.Spacebar, ' ', 0));
        await app.SendAsync(new KeyPressEvent(ConsoleKey.Spacebar, ' ', 0));
        Assert.Contains("Value: -1", app.Render(80, 24).ToString());

        await app.SendAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        await app.SendAsync(new KeyPressEvent(ConsoleKey.Enter, '\r', 0));
        Assert.Contains("Value: 0", app.Render(80, 24).ToString());
    }
    [Fact]
    public async Task Reverse_focus_wraps_and_escape_exits_after_resize()
    {
        var app = new CounterApp();
        await app.SendAsync(new KeyPressEvent(ConsoleKey.Tab, (char)9, ConsoleModifiers.Shift));
        Assert.Contains("> Reset", app.Render(60, 14).ToString());
        await app.SendAsync(new KeyPressEvent(ConsoleKey.Escape, (char)27, 0));
        Assert.True(app.ExitRequested);
    }
}

using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Interactivity.Events;
using Tessera.Demo.Desktui;
using Tessera.Demo.Desktui.Apps.FileManager;
using Tessera.Desktui;
using Xunit;

namespace Tessera.Blazor.Tests;

public sealed class DesktuiTests
{
    private static Task<bool> Key(TesseraBlazorSession app, ConsoleKey key, char ch = '\0') =>
        app.HandleKeyAsync(new KeyPressEvent(key, ch, 0));

    [Fact]
    public async Task DesktopLaunchesWindowsAndRestoresFocusAfterMinimizing()
    {
        var desk = new Desktop(Environment.CurrentDirectory, BuiltInApps.All);
        await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(80, 24, s => s.AddSingleton(desk));
        var home = await WaitFor(app, "F3 Terminal");
        Assert.Contains("F1 Files", home);
        Assert.Empty(desk.Opened);
        await Key(app, ConsoleKey.DownArrow);
        await Key(app, ConsoleKey.Enter);
        await WaitFor(app, "Name or PID");
        Assert.Equal(BuiltInApps.Processes, desk.Active);
        desk.Open(BuiltInApps.Files);
        Assert.True(desk.Visible(BuiltInApps.Processes));
        Assert.Equal(desk.Bounds(BuiltInApps.Processes).Width, desk.Bounds(BuiltInApps.Files).Left);
        desk.ToggleSize();
        Assert.Equal(desk.Width, desk.Bounds(BuiltInApps.Files).Width);
        desk.Minimize();
        Assert.Equal(BuiltInApps.Processes, desk.Active);
        Assert.False(desk.Visible(BuiltInApps.Files));
        desk.ShowLauncher();
        await WaitFor(app, "/ Desktop");
        await Key(app, ConsoleKey.Enter);
        Assert.Equal(BuiltInApps.Processes, desk.Active);
        desk.Open(BuiltInApps.Files);
        Assert.True(desk.Maximized(BuiltInApps.Files));
        desk.Resize(48, 16);
        await app.ResizeAsync(48, 16);
        var compact = await WaitFor(app, "Refresh");
        Assert.DoesNotContain("F3 Terminal", compact);
        Assert.False(desk.Visible(BuiltInApps.Processes));
    }

    [Fact]
    public async Task DirectoryNavigationPreviewAndPagingWorkAcrossWorkspaceSwitches()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var folder = directory.CreateSubdirectory("notes");
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "a.txt"), "notes from the host");
            await File.WriteAllBytesAsync(Path.Combine(folder.FullName, "b.bin"), [1, 0, 255]);
            for (int i = 0; i < 5; i++) await File.WriteAllTextAsync(Path.Combine(folder.FullName, $"z{i}.txt"), "");
            var desk = new Desktop(directory.FullName, BuiltInApps.All);
            desk.Resize(64, 16);
            await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(64, 16, s => s.AddSingleton(desk));
            await Key(app, ConsoleKey.Enter); // Launch Files from the desktop.
            await Key(app, ConsoleKey.Enter);
            Assert.Equal(folder.FullName, desk.DirectoryPath);
            await Key(app, ConsoleKey.Enter);
            await WaitFor(app, "notes from the host");
            Assert.True(await Key(app, ConsoleKey.Escape));
            await Key(app, ConsoleKey.DownArrow);
            await Key(app, ConsoleKey.Enter);
            await WaitFor(app, "binary file");
            desk.ShowLauncher(); // Show the desktop while the preview owns keyboard focus.
            await WaitFor(app, "/ Desktop");
            await Key(app, ConsoleKey.Enter);
            Assert.Equal(BuiltInApps.Files, desk.Active);
            for (int i = 0; i < 4; i++) await Key(app, ConsoleKey.DownArrow);
            await WaitFor(app, "2/2");
            desk.Open(BuiltInApps.Processes);
            await WaitFor(app, "Name or PID");
            desk.Open(BuiltInApps.Files);
            await WaitFor(app, "2/2");
            await Key(app, ConsoleKey.Backspace);
            Assert.Equal(directory.FullName, desk.DirectoryPath);
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task ProcessSearchOpensDetailsAndProtectsTheDesktopProcess()
    {
        var desk = new Desktop(Environment.CurrentDirectory, BuiltInApps.All);
        await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(80, 24, s => s.AddSingleton(desk));
        desk.Open(BuiltInApps.Processes);
        await WaitFor(app, "Name or PID");
        foreach (char digit in Environment.ProcessId.ToString()) await Key(app, ConsoleKey.D0, digit);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Tab);
        await Key(app, ConsoleKey.Enter);
        var details = await WaitFor(app, "Started");
        Assert.Contains($"PID {Environment.ProcessId}", details);
        Assert.DoesNotContain("Force stop", details);
        Assert.True(await Key(app, ConsoleKey.Escape));
    }

    [Fact]
    public async Task NotepadEditsTheWholeFileAndPreservesUntouchedBytes()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "settings.txt");
            var encoding = new System.Text.UTF8Encoding(true);
            var original = string.Concat(Enumerable.Repeat("alpha\tvalue  \r\n", 700)) + "mixed\nlast line";
            await File.WriteAllTextAsync(path, original, encoding);
            var desk = new Desktop(directory.FullName, BuiltInApps.All);
            await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(80, 24, s => s.AddSingleton(desk));
            await Key(app, ConsoleKey.Enter); // Files
            await Key(app, ConsoleKey.Enter); // Preview
            await WaitFor(app, "Edit in Notepad");
            await Key(app, ConsoleKey.Enter);
            await WaitFor(app, "alpha   value");
            await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.End, '\0', ConsoleModifiers.Control));
            await WaitFor(app, "last line");
            await Key(app, ConsoleKey.Enter);
            await Key(app, ConsoleKey.X, 'x');
            await Key(app, ConsoleKey.Tab);
            await Key(app, ConsoleKey.Enter); // Save button
            await WaitFor(app, "Saved.");
            byte[] expected = [.. encoding.GetPreamble(), .. encoding.GetBytes(original + "\nx")];
            Assert.Equal(expected, await File.ReadAllBytesAsync(path));

            await File.WriteAllTextAsync(path, "edited elsewhere");
            await Key(app, ConsoleKey.Y, 'y');
            await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.S, '\u0013', ConsoleModifiers.Control));
            await WaitFor(app, "changed on disk");
            Assert.Equal("edited elsewhere", await File.ReadAllTextAsync(path));
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task NotepadRetainsAnUntitledDraftAndSavesANewFile()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var desk = new Desktop(directory.FullName, BuiltInApps.All);
            await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(80, 24, s => s.AddSingleton(desk));
            desk.Open(BuiltInApps.Notepad);
            await WaitFor(app, "Untitled");
            await Key(app, ConsoleKey.A, 'a');
            await Key(app, ConsoleKey.Enter);
            await Key(app, ConsoleKey.B, 'b');
            await Key(app, ConsoleKey.UpArrow);
            await Key(app, ConsoleKey.Home);
            await Key(app, ConsoleKey.X, 'x');
            await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Z, '\u001a', ConsoleModifiers.Control));
            desk.ShowLauncher();
            await WaitFor(app, "/ Desktop");
            desk.Open(BuiltInApps.Notepad);
            await WaitFor(app, "Modified");
            await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.S, '\u0013', ConsoleModifiers.Control));
            await WaitFor(app, "Save file");
            foreach (var c in "new.txt") await Key(app, ConsoleKey.X, c);
            await Key(app, ConsoleKey.Enter);
            await WaitFor(app, "Saved.");
            Assert.Equal("a" + Environment.NewLine + "b", await File.ReadAllTextAsync(Path.Combine(directory.FullName, "new.txt")));
        }
        finally { directory.Delete(true); }
    }

    [Fact]
    public async Task RegisteredRazorAppLaunchesAndRetainsStateAcrossRetiling()
    {
        var meter = DesktopApp.Create<TileFixture>("meter", "Meter", ConsoleKey.F9);
        await using var desk = new Desktop(Environment.CurrentDirectory, [meter, BuiltInApps.Processes]);
        await using var app = await TesseraBlazorSession.OpenAsync<DesktopShell>(80, 24, s => s.AddSingleton(desk));
        var launcher = await WaitFor(app, "F9 Meter");
        Assert.DoesNotContain("F1 Files", launcher);
        await Key(app, ConsoleKey.Enter);
        await WaitFor(app, "Meter count 0");
        await Key(app, ConsoleKey.Enter);
        await WaitFor(app, "Meter count 1");
        await desk.HandleKeyAsync(new KeyPressEvent(ConsoleKey.F2, '\0', 0));
        var pair = await WaitFor(app, "40 columns");
        Assert.Contains("Name or PID", pair);
        var bounds = desk.Bounds(meter);
        await desk.HandleKeyAsync(new KeyPressEvent(ConsoleKey.F8, '\0', 0));
        Assert.Same(meter, desk.Active);
        Assert.Equal(bounds, desk.Bounds(meter));
        await Key(app, ConsoleKey.Enter);
        await WaitFor(app, "Meter count 2");
        await desk.HandleKeyAsync(new KeyPressEvent(ConsoleKey.F8, '\0', ConsoleModifiers.Shift));
        Assert.True(desk.Bounds(meter).Left > desk.Bounds(BuiltInApps.Processes).Left);
        Assert.Same(meter, desk.Active);
        desk.Minimize();
        Assert.Equal(80, desk.Bounds(BuiltInApps.Processes).Width);
        await desk.HandleKeyAsync(new KeyPressEvent(ConsoleKey.F9, '\0', 0));
        await WaitFor(app, "Meter count 2");
    }

    [Theory]
    [InlineData(81, 27, 4)]
    [InlineData(80, 24, 2)]
    [InlineData(48, 16, 1)]
    public async Task TilesCoverTheWorkAreaAndFocusCanReachEveryApp(int width, int height, int capacity)
    {
        await using var desk = new Desktop(Environment.CurrentDirectory, BuiltInApps.All);
        desk.Resize(width, height);
        foreach (var app in desk.Apps) desk.Open(app);
        var visited = new HashSet<DesktopApp>();
        foreach (var _ in desk.Apps)
        {
            Assert.True(visited.Add(desk.Active!));
            var cells = new HashSet<(int X, int Y)>();
            var visible = desk.Opened.Where(desk.Visible).ToArray();
            Assert.Equal(capacity, visible.Length);
            foreach (var app in visible)
            {
                var tile = desk.Bounds(app);
                for (int y = tile.Top; y < tile.Top + tile.Height; y++)
                for (int x = tile.Left; x < tile.Left + tile.Width; x++)
                {
                    Assert.InRange(y, 1, height - 2);
                    Assert.InRange(x, 0, width - 1);
                    Assert.True(cells.Add((x, y)));
                }
            }
            Assert.Equal(width * (height - 2), cells.Count);
            desk.FocusNext();
        }
    }

    [Fact]
    public async Task FilePreviewDecodesAPartialFileCutInsideAMultibyteCharacter()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            // U+20AC is three UTF-8 bytes. 8192 bytes end two bytes into a character.
            const int previewBytes = 8192;
            const string euro = "\u20AC";
            int completeCharacters = previewBytes / 3;
            var path = Path.Combine(directory.FullName, "wide.txt");
            await File.WriteAllTextAsync(path, string.Concat(Enumerable.Repeat(euro, completeCharacters + 2)), new System.Text.UTF8Encoding(false));
            byte[] raw = await File.ReadAllBytesAsync(path);
            Assert.True(raw.Length > previewBytes);
            Assert.Equal([0xE2, 0x82, 0xAC], raw.AsSpan(previewBytes - 2, 3).ToArray());

            var (info, text, canEdit) = await FilePreview.ReadAsync(new FileInfo(path));

            Assert.True(canEdit);
            Assert.Contains("first", info);
            Assert.Equal(string.Concat(Enumerable.Repeat(euro, completeCharacters)), text);
        }
        finally { directory.Delete(true); }
    }

    private static async Task<string> WaitFor(TesseraBlazorSession app, string expected)
    {
        var deadline = Environment.TickCount64 + 5000;
        string screen;
        do
        {
            screen = (await app.RenderAsync()).ToString();
            if (screen.Contains(expected)) return screen;
            await Task.Delay(10);
        } while (Environment.TickCount64 < deadline);
        Assert.Fail($"Expected {expected} in {screen}");
        return screen;
    }
}

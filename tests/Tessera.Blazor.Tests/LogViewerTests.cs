using Microsoft.AspNetCore.Components;
using Tessera.Core.Interactivity.Events;
using Tessera.Examples.LogViewer;
using Xunit;
using static Tessera.Blazor.Tests.ScreenReader;

namespace Tessera.Blazor.Tests;

public sealed class LogViewerTests
{
    [Fact]
    public async Task GeneratedEntriesRemainVisibleThroughCombinedFilters()
    {
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["AutomaticGeneration"] = false });
        await using var session = await TesseraBlazorSession.OpenAsync<LogViewer>(80, 24, parameters: parameters);
        await Key(session, ConsoleKey.Tab); // Generate
        await Key(session, ConsoleKey.Enter, '\r');
        Assert.Contains("Info: Request completed", await Screen(session));
        await Key(session, ConsoleKey.Tab); // Severity
        await Key(session, ConsoleKey.Enter, '\r'); // Info
        await Key(session, ConsoleKey.Tab); // Text
        foreach (var c in "request") await Key(session, ConsoleKey.R, c);
        await Key(session, ConsoleKey.Tab); // Older
        await Key(session, ConsoleKey.Tab); // Newer
        await Key(session, ConsoleKey.Tab); // Generate
        await Key(session, ConsoleKey.Enter, '\r'); // Warning
        await Key(session, ConsoleKey.Enter, '\r'); // Error
        await Key(session, ConsoleKey.Enter, '\r'); // Info
        var screen = await Screen(session);
        Assert.Contains("Info: Request completed", screen);
        Assert.DoesNotContain("Warning: Queue growing", screen);
        Assert.DoesNotContain("Error: Connection failed", screen);
    }

    [Fact]
    public async Task AutomaticGenerationContinuesAfterResize()
    {
        await using var session = await TesseraBlazorSession.OpenAsync<LogViewer>(80, 24);
        await session.ResizeAsync(60, 16);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!(await Screen(session)).Contains("Info: Request completed"))
            await Task.Delay(50, timeout.Token);
    }

    [Fact]
    public async Task OlderAndNewerBrowseBoundedHistory()
    {
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["AutomaticGeneration"] = false });
        await using var session = await TesseraBlazorSession.OpenAsync<LogViewer>(80, 24, parameters: parameters);
        await Key(session, ConsoleKey.Tab);
        for (var i = 0; i < 101; i++) await Key(session, ConsoleKey.Enter, '\r');
        var newest = await Screen(session);
        Assert.Contains("100 stored (limit 100)", newest);
        Assert.Contains("101 Warning: Queue growing", newest);
        await Key(session, ConsoleKey.Tab);
        await Key(session, ConsoleKey.Tab);
        await Key(session, ConsoleKey.Tab); // Older
        for (var i = 0; i < 30; i++) await Key(session, ConsoleKey.Enter, '\r');
        var oldest = await Screen(session);
        Assert.Contains("2 Warning: Queue growing", oldest);
        Assert.DoesNotContain("1 Info: Request completed", oldest);
        await Key(session, ConsoleKey.Tab); // Newer
        for (var i = 0; i < 30; i++) await Key(session, ConsoleKey.Enter, '\r');
        Assert.Contains("101 Warning: Queue growing", await Screen(session));
    }

    [Fact]
    public async Task PartialOldestPageDoesNotRepeatNewerEntries()
    {
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["AutomaticGeneration"] = false });
        await using var session = await TesseraBlazorSession.OpenAsync<LogViewer>(80, 24, parameters: parameters);
        await Key(session, ConsoleKey.Tab); // Generate
        for (var i = 0; i < 5; i++) await Key(session, ConsoleKey.Enter, '\r');
        var newest = await Screen(session);
        Assert.Contains("2 Warning: Queue growing", newest);
        Assert.DoesNotContain("1 Info: Request completed", newest);

        await Key(session, ConsoleKey.Tab); // Severity
        await Key(session, ConsoleKey.Tab); // Text
        await Key(session, ConsoleKey.Tab); // Older
        await Key(session, ConsoleKey.Enter, '\r');
        var oldest = await Screen(session);
        Assert.Contains("1 Info: Request completed", oldest);
        Assert.DoesNotContain("2 Warning: Queue growing", oldest);
        Assert.DoesNotContain("3 Error: Connection failed", oldest);
        Assert.DoesNotContain("4 Info: Request completed", oldest);

        await Key(session, ConsoleKey.Tab); // Newer
        await Key(session, ConsoleKey.Enter, '\r');
        newest = await Screen(session);
        Assert.Contains("5 Warning: Queue growing", newest);
        Assert.DoesNotContain("1 Info: Request completed", newest);
    }

    private static Task<bool> Key(TesseraBlazorSession session, ConsoleKey key, char c = '\0') =>
        session.HandleKeyAsync(new KeyPressEvent(key, c, 0));


}

using Tessera.Examples.FileExplorer;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Xunit;

public sealed class ExplorerTests
{
    [Fact]
    public async Task EnterNavigatesToSelectedDirectoryAndBackspaceReturns()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(root, "child"));
        try
        {
            var explorer = new Explorer(root, 60, 10);
            Assert.Contains("> [D] child", explorer.Render().ToString());
            await explorer.KeyAsync(ConsoleKey.Enter);
            Assert.Contains(Path.Combine(root, "child"), explorer.Render().ToString());
            await explorer.KeyAsync(ConsoleKey.Backspace);
            Assert.Contains("> [D] child", explorer.Render().ToString());
        }
        finally { Directory.Delete(root, true); }
    }
    [Fact]
    public async Task SelectionScrollsAndResizeKeepsSelectionVisible()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        try
        {
            for (var i = 0; i < 8; i++) File.WriteAllText(Path.Combine(root, $"file{i}"), "unchanged");
            var explorer = new Explorer(root, 40, 7);
            for (var i = 0; i < 6; i++) await explorer.KeyAsync(ConsoleKey.DownArrow);
            Assert.Contains("> [F] file6", explorer.Render().ToString());
            await explorer.ResizeAsync(40, 6);
            Assert.Contains("> [F] file6", explorer.Render().ToString());
            await explorer.KeyAsync(ConsoleKey.Enter);
            Assert.Equal("unchanged", File.ReadAllText(Path.Combine(root, "file6")));
            Assert.Contains("> [F] file6", explorer.Render().ToString());
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task SelectionHighlightMovesWithKeyboardFocus()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "first"), "");
            File.WriteAllText(Path.Combine(root, "second"), "");
            var explorer = new Explorer(root, 60, 8);
            var before = explorer.Render();
            Assert.NotEqual(before[0, 3].Background, before[0, 4].Background);

            await explorer.KeyAsync(ConsoleKey.DownArrow);
            var after = explorer.Render();
            Assert.Equal(before[0, 3].Background, after[0, 4].Background);
            Assert.Equal(before[0, 4].Background, after[0, 3].Background);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task TypingFiltersEntriesAndBackspaceRestoresThem()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Request"));
            File.WriteAllText(Path.Combine(root, "other"), "");
            var explorer = new Explorer(root, 60, 10);
            await explorer.DispatchAsync(new QueuedEvent(new KeyPressEvent(ConsoleKey.R, 'r', 0)));
            await explorer.DispatchAsync(new QueuedEvent(new KeyPressEvent(ConsoleKey.Q, 'q', 0)));
            Assert.Contains("No matching entries", explorer.Render().ToString());
            Assert.False(explorer.ExitRequested);

            await explorer.KeyAsync(ConsoleKey.Backspace);
            await explorer.DispatchAsync(new QueuedEvent(new KeyPressEvent(ConsoleKey.E, 'E', 0)));
            var filtered = explorer.Render().ToString();
            Assert.Contains("> [D] Request", filtered);
            Assert.DoesNotContain("[F] other", filtered);

            await explorer.KeyAsync(ConsoleKey.Enter);
            Assert.Contains("FILTER  [ _ ]", explorer.Render().ToString());
            await explorer.KeyAsync(ConsoleKey.Backspace);
            Assert.Contains("[F] other", explorer.Render().ToString());
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task RefreshUpdatesEntriesWithoutClearingTheFilter()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        try
        {
            var oldFile = Path.Combine(root, "report-old.txt");
            File.WriteAllText(oldFile, "");
            File.WriteAllText(Path.Combine(root, "notes.txt"), "");
            var explorer = new Explorer(root, 60, 10);
            await explorer.DispatchAsync(new QueuedEvent(new KeyPressEvent(ConsoleKey.R, 'r', 0)));
            Assert.Contains("> [F] report-old.txt", explorer.Render().ToString());

            File.Delete(oldFile);
            File.WriteAllText(Path.Combine(root, "report-new.txt"), "");
            await explorer.DispatchAsync(new QueuedEvent(new KeyPressEvent(ConsoleKey.R, '\0', ConsoleModifiers.Control)));

            var refreshed = explorer.Render().ToString();
            Assert.Contains("FILTER  [ r_ ]", refreshed);
            Assert.Contains("> [F] report-new.txt", refreshed);
            Assert.DoesNotContain("report-old.txt", refreshed);
            Assert.DoesNotContain("notes.txt", refreshed);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task FailedReadKeepsDirectoryAndRefreshRecovers()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var child = Path.Combine(root, "child");
        Directory.CreateDirectory(child);
        try
        {
            var explorer = new Explorer(root, 100, 8);
            Directory.Delete(child);
            await explorer.KeyAsync(ConsoleKey.Enter);
            Assert.Contains("Cannot read directory", explorer.Render().ToString());
            Directory.CreateDirectory(child);
            await explorer.KeyAsync(ConsoleKey.Enter);
            Assert.Contains(child, explorer.Render().ToString());
            Assert.DoesNotContain("Cannot read directory", explorer.Render().ToString());
            await explorer.KeyAsync(ConsoleKey.Escape);
            Assert.True(explorer.ExitRequested);
        }
        finally { Directory.Delete(root, true); }
    }
}

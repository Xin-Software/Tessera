using Microsoft.AspNetCore.Components;
using Tessera.Core.Interactivity.Events;

namespace Tessera.Desktui;

/// <summary>A compiled Razor app that can be included in a desktop's launcher.</summary>
public sealed class DesktopApp
{
    public string Id { get; }
    public string Name { get; }
    public Type View { get; }
    public string Icon { get; }
    public ConsoleKey? Shortcut { get; }
    internal Func<AppRuntime>? CreateRuntime { get; }
    public Func<AppWindow, string, Task>? OpenTextFile { get; }

    private DesktopApp(string id, string name, Type view, string icon, ConsoleKey? shortcut, Func<AppRuntime>? runtime, Func<AppWindow, string, Task>? openTextFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (shortcut is not null && (shortcut is < ConsoleKey.F1 or > ConsoleKey.F12
            or ConsoleKey.F4 or ConsoleKey.F5 or ConsoleKey.F6 or ConsoleKey.F8 or ConsoleKey.F10))
            throw new ArgumentException("Choose an unreserved function key.", nameof(shortcut));
        OpenTextFile = openTextFile;
        (Id, Name, View, Icon, Shortcut, CreateRuntime) = (id, name, view, icon, shortcut, runtime);
    }

    public static DesktopApp Create<TView>(string id, string name, ConsoleKey? shortcut = null,
        string icon = "┌─────┐\n│  ▪  │\n└─────┘", Func<AppRuntime>? runtime = null,
        Func<AppWindow, string, Task>? openTextFile = null) where TView : IComponent =>
        new(id, name, typeof(TView), icon, shortcut, runtime, openTextFile);

    public string Caption => Shortcut is null ? Name : $"{Shortcut} {Name}";
}

/// <summary>Available as a cascading parameter inside each app view. Dimensions are in terminal cells.</summary>
public readonly record struct AppWindow(DesktopApp App, WindowBounds Bounds, bool Active, bool Visible, AppRuntime? Runtime)
{
    public int Columns => Math.Max(1, Bounds.Width - 4);
}

/// <summary>Optional per-launch state and OS integration. One instance belongs to one desktop.</summary>
public abstract class AppRuntime : IAsyncDisposable
{
    public virtual void Activated() { }
    public virtual bool Busy => false;
    public virtual string? QuitWarning => null;
    public virtual ValueTask<bool> HandleKeyAsync(Desktop desktop, AppWindow window, KeyPressEvent key, CancellationToken token) =>
        ValueTask.FromResult(false);
    public virtual ValueTask UpdateAsync(Desktop desktop, AppWindow window, CancellationToken token) => ValueTask.CompletedTask;
    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

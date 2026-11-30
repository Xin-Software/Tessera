using Tessera.Desktui;

namespace Tessera.Demo.Desktui;

public static class BuiltInApps
{
    public static DesktopApp Files => Apps.FileManager.Files.Registration;
    public static DesktopApp Processes => Apps.ProcessManager.Processes.Registration;
    public static DesktopApp Terminal => Apps.TerminalApp.Terminal.Registration;
    public static DesktopApp Notepad => Apps.TextEditor.Notepad.Registration;
    public static IReadOnlyList<DesktopApp> All { get; } = Array.AsReadOnly(new[] { Files, Processes, Terminal, Notepad });
}

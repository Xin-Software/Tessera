namespace Tessera.Drivers.AnsiTerminal;

public static class AnsiCommands
{
    public const string Reset = "\u001b[0m";
    public const string ClearScreen = "\u001b[2J";
    public const string HideCursor = "\u001b[?25l";
    public const string ShowCursor = "\u001b[?25h";
    public const string MoveCursorHome = "\u001b[H";

    public static string MoveCursor(int row, int col) => $"\u001b[{row};{col}H";
    public static string SetForegroundColor(int r, int g, int b) => $"\u001b[38;2;{r};{g};{b}m";
    public static string SetBackgroundColor(int r, int g, int b) => $"\u001b[48;2;{r};{g};{b}m";
}
using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering.Canvas;

/// <summary>
/// Retained list of drawing commands for a canvas node.
/// Coordinates are local to the node's content bounds (top-left is (0,0)).
/// </summary>
public sealed class CanvasCommandList
{
    private readonly List<CanvasCommand> _commands = new();

    public IReadOnlyList<CanvasCommand> Commands => _commands;

    /// <summary>
    /// Increments each time the command list is mutated.
    /// </summary>
    public int Version { get; private set; }

    public void Reset()
    {
        _commands.Clear();
        Version++;
    }

    /// <summary>
    /// Clears the canvas content area to a solid background.
    /// </summary>
    public void Clear(RgbaColor background)
    {
        _commands.Add(CanvasCommand.Clear(background));
        Version++;
    }

    public void FillRect(Rectangle rect, RgbaColor background)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        _commands.Add(CanvasCommand.FillBackground(rect, background));
        Version++;
    }

    public void DrawBorder(Rectangle rect, Border border)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        if (border.Style == BorderStyle.None)
            return;

        _commands.Add(CanvasCommand.DrawBorder(rect, border));
        Version++;
    }

    public void Write(int x, int y, string text, RgbaColor? fg = null, RgbaColor? bg = null, TextStyle style = TextStyle.None)
    {
        if (string.IsNullOrEmpty(text))
            return;

        _commands.Add(CanvasCommand.WriteText(x, y, text, fg, bg, style, unbound: false));
        Version++;
    }

    public void WriteUnbound(int x, int y, string text, RgbaColor? fg = null, RgbaColor? bg = null, TextStyle style = TextStyle.None)
    {
        if (string.IsNullOrEmpty(text))
            return;

        _commands.Add(CanvasCommand.WriteText(x, y, text, fg, bg, style, unbound: true));
        Version++;
    }
}

public enum CanvasCommandKind
{
    Clear,
    FillBackground,
    DrawBorder,
    WriteText,
}

public readonly record struct CanvasCommand(
    CanvasCommandKind Kind,
    Rectangle Rect,
    Border Border,
    int X,
    int Y,
    string? Text,
    RgbaColor? Foreground,
    RgbaColor? Background,
    TextStyle Style,
    bool Unbound,
    RgbaColor Fill)
{
    public static CanvasCommand Clear(RgbaColor bg)
        => new(
            CanvasCommandKind.Clear,
            default,
            default,
            0,
            0,
            null,
            null,
            null,
            TextStyle.None,
            Unbound: false,
            Fill: bg);

    public static CanvasCommand FillBackground(Rectangle rect, RgbaColor bg)
        => new(
            CanvasCommandKind.FillBackground,
            rect,
            default,
            0,
            0,
            null,
            null,
            null,
            TextStyle.None,
            Unbound: false,
            Fill: bg);

    public static CanvasCommand DrawBorder(Rectangle rect, Border border)
        => new(
            CanvasCommandKind.DrawBorder,
            rect,
            border,
            0,
            0,
            null,
            null,
            null,
            TextStyle.None,
            Unbound: false,
            Fill: default);

    public static CanvasCommand WriteText(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style, bool unbound)
        => new(
            CanvasCommandKind.WriteText,
            default,
            default,
            x,
            y,
            text,
            fg,
            bg,
            style,
            Unbound: unbound,
            Fill: default);
}

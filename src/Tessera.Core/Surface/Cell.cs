using System.Text;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Surface;

public enum CellFlags : byte
{
    None = 0,
    NoChange = 1,
}

public readonly record struct Cell
{
    public Rune Rune { get; init; }
    public RgbaColor? Foreground { get; init; }
    public RgbaColor? Background { get; init; }
    public TextStyle Style { get; init; }
    public CellFlags Flags { get; init; }

    public Cell()
    {
        Rune = new Rune(' ');
        Foreground = null;
        Background = null;
        Style = TextStyle.None;
        Flags = CellFlags.None;
    }

    public Cell(
        Rune rune, 
        RgbaColor? foreground, 
        RgbaColor? background, 
        TextStyle style = TextStyle.None)
    {
        Rune = rune;
        Foreground = foreground;
        Background = background;
        Style = style;
        Flags = CellFlags.None;
    }

    public static Cell Empty => new();

    /// <summary>
    /// Sentinel value indicating "no change" for differential rendering.
    /// When a cell has this value, the renderer should skip it.
    /// </summary>
    public static Cell NoChange => new Cell 
    { 
        Rune = new Rune(' '),
        Foreground = null,
        Background = null,
        Style = TextStyle.None,
        Flags = CellFlags.NoChange
    };

    /// <summary>
    /// Returns true if this cell represents "no change" in differential rendering.
    /// </summary>
    public bool IsNoChange => (Flags & CellFlags.NoChange) != 0;
}
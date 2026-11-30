using Tessera.Core.Values;

namespace Tessera.Core.BoxModel;

/// <summary>
/// Represents the border for all four sides of a box.
/// </summary>
public readonly record struct Border
{
    public LengthValue Top { get; }
    public LengthValue Right { get; }
    public LengthValue Bottom { get; }
    public LengthValue Left { get; }
    public BorderStyle Style { get; }
    public RgbaColor? Color { get; }

    private Border(
        LengthValue top,
        LengthValue right,
        LengthValue bottom,
        LengthValue left,
        BorderStyle style = BorderStyle.Solid,
        RgbaColor? color = null)
    {
        if (top.IsAuto || right.IsAuto || bottom.IsAuto || left.IsAuto)
            throw new ArgumentException("Border sides cannot be 'auto'.");
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
        Style = style;
        Color = color;
    }

    public static Border FromSides(
        LengthValue top,
        LengthValue right,
        LengthValue bottom,
        LengthValue left,
        BorderStyle style = BorderStyle.Solid,
        RgbaColor? color = null)
        => new(top, right, bottom, left, style, color);

    public static Border None => new(
        LengthValue.FromCells(0),
        LengthValue.FromCells(0),
        LengthValue.FromCells(0),
        LengthValue.FromCells(0),
        BorderStyle.None,
        null);

    /// <summary>
    /// Creates a border with the same width on all sides.
    /// </summary>
    public static Border Uniform(LengthValue value, BorderStyle style = BorderStyle.Solid, RgbaColor? color = null)
        => new(value, value, value, value, style, color);

    /// <summary>
    /// Resolves the border to concrete box insets based on available dimensions.
    /// Borders always occupy a single cell, regardless of specified thickness.
    /// The thickness is conveyed through character choice (heavy vs light lines).
    /// </summary>
    public BoxInsets Resolve(int availableWidth, int availableHeight, IUnitConverter unitConverter)
    {
        if (Style == BorderStyle.None)
            return BoxInsets.Zero;

        // Check if border exists (non-zero width)
        var hasTop = Top.Resolve(availableHeight, true, unitConverter) > 0;
        var hasRight = Right.Resolve(availableWidth, false, unitConverter) > 0;
        var hasBottom = Bottom.Resolve(availableHeight, true, unitConverter) > 0;
        var hasLeft = Left.Resolve(availableWidth, false, unitConverter) > 0;

        // Always use 1 cell for borders that exist, 0 for those that don't
        return new BoxInsets(
            hasTop ? 1 : 0,
            hasRight ? 1 : 0,
            hasBottom ? 1 : 0,
            hasLeft ? 1 : 0
        );
    }
    
    /// <summary>
    /// Gets the actual border width values for visual thickness representation.
    /// Used by DrawBorder to determine which characters to use.
    /// </summary>
    public (int Top, int Right, int Bottom, int Left) GetVisualThickness(int availableWidth, int availableHeight, IUnitConverter unitConverter)
    {
        if (Style == BorderStyle.None)
            return (0, 0, 0, 0);

        return (
            Top.Resolve(availableHeight, true, unitConverter),
            Right.Resolve(availableWidth, false, unitConverter),
            Bottom.Resolve(availableHeight, true, unitConverter),
            Left.Resolve(availableWidth, false, unitConverter)
        );
    }
}

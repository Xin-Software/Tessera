using Tessera.Core.Values;

namespace Tessera.Core.BoxModel;

/// <summary>
/// Represents padding values for an element (in cells).
/// Can be specified as fixed values or percentages.
/// </summary>
public readonly record struct Padding
{
    public LengthValue Top { get; }
    public LengthValue Right { get; }
    public LengthValue Bottom { get; }
    public LengthValue Left { get; }

    private Padding(LengthValue top, LengthValue right, LengthValue bottom, LengthValue left)
    {
        if (top.IsAuto || right.IsAuto || bottom.IsAuto || left.IsAuto)
            throw new ArgumentException("Padding sides cannot be 'auto'.");
        
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    public static Padding FromSides(
        LengthValue top, 
        LengthValue right, 
        LengthValue bottom, 
        LengthValue left)
        => new(top, right, bottom, left);
    
    public static Padding None => new(
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0));

    public static Padding Uniform(LengthValue value)
        => new(value, value, value, value);

    /// <summary>
    /// Resolves padding to concrete cell values based on available dimensions.
    /// </summary>
    public BoxInsets Resolve(int availableWidth, int availableHeight, IUnitConverter unitConverter)
    {
        var top = Top.Resolve(availableHeight, true, unitConverter);
        var bottom = Bottom.Resolve(availableHeight, true, unitConverter);
        var left = Left.Resolve(availableWidth, false, unitConverter);
        var right = Right.Resolve(availableWidth, false, unitConverter);

        // Create initial insets
        var insets = new BoxInsets(top, right, bottom, left);

        // Clamp to ensure content area >= 0
        return insets.Clamp(availableWidth, availableHeight, minContentWidth: 0, minContentHeight: 0);
    }
}

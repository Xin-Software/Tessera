namespace Tessera.Core.Layout;

/// <summary>
/// Represents size constraints for both dimensions (width and height) of a box.
/// Used during layout measurement to enforce size bounds.
/// </summary>
public readonly record struct BoxConstraints(
    SizeConstraint Width,
    SizeConstraint Height
)
{
    /// <summary>
    /// Creates unbounded constraints (0 to int.MaxValue for both dimensions).
    /// </summary>
    public static BoxConstraints Unbounded => new(
        SizeConstraint.Unbounded,
        SizeConstraint.Unbounded
    );
    
    /// <summary>
    /// Creates fixed-size constraints where min equals max for both dimensions.
    /// </summary>
    public static BoxConstraints Fixed(int width, int height) => new(
        SizeConstraint.Fixed(width),
        SizeConstraint.Fixed(height)
    );

    public static BoxConstraints FromAvailableSize(Tessera.Core.Geometry.Size availableSize) => new(
        new SizeConstraint(0, availableSize.Width),
        new SizeConstraint(0, availableSize.Height)
    );
    
    /// <summary>
    /// Clamps a size to these constraints.
    /// </summary>
    public (int Width, int Height) Constrain(int width, int height) => (
        Width.Clamp(width),
        Height.Clamp(height)
    );
}
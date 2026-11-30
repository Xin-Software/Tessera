namespace Tessera.Core.Layout;

/// <summary>
/// Represents minimum and maximum size constraints for a single dimension (width or height).
/// Used to enforce size bounds during layout measurement.
/// </summary>
public readonly record struct SizeConstraint
{
    public int Min { get; }
    public int Max { get; }

    public SizeConstraint(int min, int max)
    {
        if (min < 0)
            throw new ArgumentException("Minimum size cannot be negative.", nameof(min));
        
        if (max < min)
            throw new ArgumentException("Maximum size cannot be less than minimum size.", nameof(max));
        
        Min = min;
        Max = max;
    }

    /// <summary>
    /// Creates an unbounded constraint (0 to int.MaxValue).
    /// </summary>
    public static SizeConstraint Unbounded => new SizeConstraint(0, int.MaxValue);
    
    /// <summary>
    /// Creates a fixed-size constraint where min equals max.
    /// </summary>
    public static SizeConstraint Fixed(int size) => new SizeConstraint(size, size);

    /// <summary>
    /// Clamps a value to this constraint's min/max bounds.
    /// </summary>
    public int Clamp(int value)
        => Math.Clamp(value, Min, Max);
}
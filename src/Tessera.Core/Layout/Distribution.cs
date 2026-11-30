namespace Tessera.Core.Layout;

/// <summary>
/// Defines how available space is distributed along the main axis between and around items.
/// </summary>
public enum Distribution
{
    /// <summary>Pack items toward the start, leaving extra space at the end.</summary>
    Start,
    
    /// <summary>Pack items in the center, leaving extra space at both ends.</summary>
    Center,
    
    /// <summary>Pack items toward the end, leaving extra space at the start.</summary>
    End,
    
    /// <summary>First item at start, last at end, equal spacing between items.</summary>
    SpaceBetween,
    
    /// <summary>Equal spacing around each item (half-size space at edges).</summary>
    SpaceAround,
    
    /// <summary>Equal spacing between all items and edges.</summary>
    SpaceEvenly,
}
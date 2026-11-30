namespace Tessera.Core.Layout;

/// <summary>
/// Defines how items are aligned along the cross axis (perpendicular to the main layout axis).
/// Also used for grid item alignment within cells.
/// </summary>
public enum Alignment
{
    /// <summary>Align to the start of the cross axis (top for rows, left for columns).</summary>
    Start,
    
    /// <summary>Align to the center of the cross axis.</summary>
    Center,
    
    /// <summary>Align to the end of the cross axis (bottom for rows, right for columns).</summary>
    End,
    
    /// <summary>Stretch to fill the cross axis.</summary>
    Stretch,
    
    /// <summary>Align based on text baseline (primarily for text content).</summary>
    Baseline,
}
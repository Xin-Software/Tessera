namespace Tessera.Core.Layout;

/// <summary>
/// Defines whether items should wrap to a new line when they exceed available space.
/// </summary>
public enum Wrap 
{ 
    /// <summary>All items stay on a single line/column, may overflow.</summary>
    None,
    
    /// <summary>Items wrap to the next line/column when space is exhausted.</summary>
    Wrap 
}
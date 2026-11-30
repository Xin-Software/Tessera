namespace Tessera.Core.Layout.Grid;

/// <summary>
/// Defines a grid track or a repeating pattern of tracks.
/// Corresponds to CSS Grid's repeat() function.
/// </summary>
public readonly record struct GridTrackDefinition
{
    private readonly int _count;
    private readonly GridTrackSize[]? _pattern;

    public int Count => _count;
    public IReadOnlyList<GridTrackSize> Pattern => _pattern ?? Array.Empty<GridTrackSize>();

    public bool IsValid => Count > 0 && Pattern.Count > 0;
    
    private GridTrackDefinition(int count, GridTrackSize[] pattern)
    {
        if (count <= 0)
            throw new ArgumentException("Count must be positive.", nameof(count));
        if (pattern == null || pattern.Length == 0)
            throw new ArgumentException("Pattern cannot be null or empty.", nameof(pattern));
        
        _count = count;
        _pattern = pattern.ToArray();
    }

    /// <summary>
    /// Creates a single track definition.
    /// </summary>
    public static GridTrackDefinition Single(GridTrackSize size)
        => new GridTrackDefinition(1, new[] { size });
    
    /// <summary>
    /// Creates a repeating pattern of tracks.
    /// E.g., Repeat(3, [100px, 2fr]) expands to [100px, 2fr, 100px, 2fr, 100px, 2fr].
    /// </summary>
    public static GridTrackDefinition Repeat(int count, params GridTrackSize[] pattern)
        => new GridTrackDefinition(count, pattern);
}
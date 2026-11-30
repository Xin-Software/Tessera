namespace Tessera.Core.Layout.Grid;

/// <summary>
/// Defines the track template for a grid axis (rows or columns).
/// Contains a list of track definitions that may include repeating patterns.
/// </summary>
public readonly record struct GridAxisTemplate
{
    private static readonly GridTrackDefinition[] DefaultTracks =
        [GridTrackDefinition.Single(GridTrackSize.Auto())];

    private readonly GridTrackDefinition[]? _tracks;

    public IReadOnlyList<GridTrackDefinition> Tracks => _tracks ?? DefaultTracks;

    private GridAxisTemplate(GridTrackDefinition[] tracks)
    {
        _tracks = tracks;
    }

    /// <summary>
    /// Creates a simple template from individual track sizes without repeating patterns.
    /// </summary>
    public static GridAxisTemplate Simple(params GridTrackSize[] tracks)
    {
        if (tracks == null || tracks.Length == 0)
            throw new ArgumentException("Must provide at least one track.", nameof(tracks));

        var defs = tracks.Select(static t => GridTrackDefinition.Single(t)).ToArray();
        return new GridAxisTemplate(defs);
    }

    /// <summary>
    /// Creates a template from one or more track definitions.
    /// If no valid definitions are provided, the template defaults to a single auto track.
    /// </summary>
    public static GridAxisTemplate FromDefinitions(params GridTrackDefinition[] trackDefinitions)
    {
        if (trackDefinitions == null)
            throw new ArgumentNullException(nameof(trackDefinitions));

        return FromDefinitions((IReadOnlyList<GridTrackDefinition>)trackDefinitions);
    }

    /// <summary>
    /// Creates a template from one or more track definitions.
    /// If no valid definitions are provided, the template defaults to a single auto track.
    /// </summary>
    public static GridAxisTemplate FromDefinitions(IReadOnlyList<GridTrackDefinition> trackDefinitions)
    {
        if (trackDefinitions == null)
            throw new ArgumentNullException(nameof(trackDefinitions));

        var normalized = Normalize(trackDefinitions);
        return new GridAxisTemplate(normalized);
    }

    /// <summary>
    /// Expands all track definitions into a flat list by repeating patterns.
    /// E.g., repeat(3, [100px, 2fr]) becomes [100px, 2fr, 100px, 2fr, 100px, 2fr].
    /// </summary>
    public IReadOnlyList<GridTrackSize> Expand()
    {
        var expanded = new List<GridTrackSize>();
        foreach (var trackDef in Tracks)
        {
            if (!trackDef.IsValid)
                continue;

            for (int i = 0; i < trackDef.Count; i++)
            {
                expanded.AddRange(trackDef.Pattern);
            }
        }
        return expanded;
    }

    /// <summary>
    /// Calculates the total number of tracks after expanding all repetitions.
    /// </summary>
    public int GetTrackCount()
    {
        var count = 0;
        foreach (var td in Tracks)
        {
            if (!td.IsValid)
                continue;

            count += td.Count * td.Pattern.Count;
        }

        return count;
    }

    private static GridTrackDefinition[] Normalize(IReadOnlyList<GridTrackDefinition> trackDefinitions)
    {
        if (trackDefinitions.Count == 0)
            return DefaultTracks;

        var valid = new List<GridTrackDefinition>(trackDefinitions.Count);
        for (var i = 0; i < trackDefinitions.Count; i++)
        {
            var td = trackDefinitions[i];
            if (td.IsValid)
                valid.Add(td);
        }

        return valid.Count == 0 ? DefaultTracks : valid.ToArray();
    }
}
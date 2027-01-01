namespace Tessera.Css.Models.Nodes.Grid;

public sealed class RepeatTrackNode : ICssParsingNode<GridTemplateColumns.GridTrack>
{
    public bool TryMatch(CssTokenStream stream, out GridTemplateColumns.GridTrack result)
        => GridTracks.Columns.TryMatchRepeat(stream, out result);
}

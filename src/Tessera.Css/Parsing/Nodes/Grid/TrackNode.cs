namespace Tessera.Css.Models.Nodes.Grid;

public sealed class TrackNode : ICssParsingNode<GridTemplateColumns.GridTrack>
{
    public bool TryMatch(CssTokenStream stream, out GridTemplateColumns.GridTrack result)
        => GridTracks.Columns.TryMatchTrack(stream, out result);
}

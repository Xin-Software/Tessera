namespace Tessera.Css.Models.Nodes.Grid;

public sealed class RowTrackNode : ICssParsingNode<GridTemplateRows.GridTrack>
{
    public bool TryMatch(CssTokenStream stream, out GridTemplateRows.GridTrack result)
        => GridTracks.Rows.TryMatchTrack(stream, out result);
}

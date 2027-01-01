namespace Tessera.Css.Models.Nodes.Grid;

public sealed class RowRepeatTrackNode : ICssParsingNode<GridTemplateRows.GridTrack>
{
    public bool TryMatch(CssTokenStream stream, out GridTemplateRows.GridTrack result)
        => GridTracks.Rows.TryMatchRepeat(stream, out result);
}

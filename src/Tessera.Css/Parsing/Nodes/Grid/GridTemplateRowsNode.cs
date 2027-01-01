namespace Tessera.Css.Models.Nodes.Grid;

public sealed class GridTemplateRowsNode : ICssParsingNode<IReadOnlyList<GridTemplateRows.GridTrack>>
{
    public bool TryMatch(CssTokenStream stream, out IReadOnlyList<GridTemplateRows.GridTrack> result)
        => GridTracks.Rows.TryMatchTemplate(stream, out result);
}

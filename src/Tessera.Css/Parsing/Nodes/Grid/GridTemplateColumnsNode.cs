namespace Tessera.Css.Models.Nodes.Grid;

public sealed class GridTemplateColumnsNode : ICssParsingNode<IReadOnlyList<GridTemplateColumns.GridTrack>>
{
    public bool TryMatch(CssTokenStream stream, out IReadOnlyList<GridTemplateColumns.GridTrack> result)
        => GridTracks.Columns.TryMatchTemplate(stream, out result);
}

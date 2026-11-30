namespace Tessera.Css.Models.Nodes.Grid;

public sealed class GridTemplateRowsNode : ICssParsingNode<IReadOnlyList<GridTemplateRows.GridTrack>>
{
    private readonly RowRepeatTrackNode _repeatTrackNode = new();
    private readonly RowTrackNode _trackNode = new();

    public bool TryMatch(CssTokenStream stream, out IReadOnlyList<GridTemplateRows.GridTrack> result)
    {
        var tracks = new List<GridTemplateRows.GridTrack>();
        stream.SkipWhitespace();

        while (true)
        {
            GridTemplateRows.GridTrack? track;

            if (_repeatTrackNode.TryMatch(stream, out var repeatTrack))
            {
                track = repeatTrack;
            }
            else if (_trackNode.TryMatch(stream, out var singleTrack))
            {
                track = singleTrack;
            }
            else
            {
                break;
            }

            tracks.Add(track);
            stream.SkipWhitespace();

            while (stream.Peek().Type == CssTokenType.Comma)
            {
                stream.Consume(); // consume ','
                stream.SkipWhitespace();
            }
        }

        if (tracks.Count == 0 || stream.Peek().Type != CssTokenType.EOF)
        {
            result = Array.Empty<GridTemplateRows.GridTrack>();
            return false;
        }

        result = tracks;
        return true;
    }
}

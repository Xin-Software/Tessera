namespace Tessera.Css.Models.Nodes.Grid;

public sealed class GridTemplateColumnsNode : ICssParsingNode<IReadOnlyList<GridTemplateColumns.GridTrack>>
{
    private readonly RepeatTrackNode _repeatTrackNode = new();
    private readonly TrackNode _trackNode = new();

    public bool TryMatch(CssTokenStream stream, out IReadOnlyList<GridTemplateColumns.GridTrack> result)
    {
        var tracks = new List<GridTemplateColumns.GridTrack>();
        stream.SkipWhitespace();

        while (true)
        {
            GridTemplateColumns.GridTrack? track;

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
            result = Array.Empty<GridTemplateColumns.GridTrack>();
            return false;
        }

        result = tracks;
        return true;
    }
}
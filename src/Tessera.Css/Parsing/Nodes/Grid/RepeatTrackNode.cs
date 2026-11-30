using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Grid;

public sealed class RepeatTrackNode : ICssParsingNode<GridTemplateColumns.GridTrack>
{
    private readonly NumberNode _numberNode = new();
    private readonly TrackNode _trackNode = new();

    public bool TryMatch(CssTokenStream stream, out GridTemplateColumns.GridTrack result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();

        // check 'repeat'
        if (!new IdentNode("repeat").TryMatch(stream, out _))
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        stream.SkipWhitespace();

        // check '('
        if (!stream.Match(CssTokenType.LParen, out _))
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        stream.SkipWhitespace();

        // check count number
        if (!_numberNode.TryMatch(stream, out var countDouble) || countDouble < 1 ||
            countDouble > int.MaxValue || countDouble != Math.Truncate(countDouble))
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        var count = (int)Math.Max(1, Math.Round(countDouble));

        stream.SkipWhitespace();

        // expect comma
        if (!stream.Match(CssTokenType.Comma, out _))
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        stream.SkipWhitespace();

        // parse tracks
        var pattern = new List<GridTemplateColumns.GridTrack>();
        while (true)
        {
            if (!_trackNode.TryMatch(stream, out var track))
            {
                break;
            }

            pattern.Add(track);
            stream.SkipWhitespace();

            // check for comma separator
            if (stream.Match(CssTokenType.Comma, out _))
            {
                stream.SkipWhitespace();
            }
        }
        
        // must have at least one track
        if (pattern.Count == 0)
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        // check ')'
        if (!stream.Match(CssTokenType.RParen, out _))
        {
            stream.Reset(mark);
            result = null!;
            return false;
        }

        result = new GridTemplateColumns.RepeatTrack(count, pattern);
        return true;
    }
}
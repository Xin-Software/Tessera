using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Grid;

// Both axes use the same grammar but expose different public track records.
internal static class GridTracks
{
    internal static readonly GridTrackParser<GridTemplateColumns.GridTrack> Columns = new(
        () => new GridTemplateColumns.AutoTrack(),
        cells => new GridTemplateColumns.FixedTrack(cells),
        fraction => new GridTemplateColumns.FractionTrack(fraction),
        length => new GridTemplateColumns.LengthTrack(length),
        (count, pattern) => new GridTemplateColumns.RepeatTrack(count, pattern));

    internal static readonly GridTrackParser<GridTemplateRows.GridTrack> Rows = new(
        () => new GridTemplateRows.AutoTrack(),
        cells => new GridTemplateRows.FixedTrack(cells),
        fraction => new GridTemplateRows.FractionTrack(fraction),
        length => new GridTemplateRows.LengthTrack(length),
        (count, pattern) => new GridTemplateRows.RepeatTrack(count, pattern));
}

internal sealed class GridTrackParser<TTrack>(
    Func<TTrack> auto,
    Func<int, TTrack> fixedTrack,
    Func<double, TTrack> fraction,
    Func<LengthValue, TTrack> length,
    Func<int, IReadOnlyList<TTrack>, TTrack> repeat) where TTrack : class
{
    private static readonly IdentNode AutoKeyword = new("auto");
    private static readonly IdentNode RepeatKeyword = new("repeat");
    private static readonly NumberNode Number = new();

    internal bool TryMatchTemplate(CssTokenStream stream, out IReadOnlyList<TTrack> result)
    {
        var tracks = new List<TTrack>();
        stream.SkipWhitespace();

        while (TryMatchRepeat(stream, out var track) || TryMatchTrack(stream, out track))
        {
            tracks.Add(track);
            stream.SkipWhitespace();
            while (stream.Match(CssTokenType.Comma, out _))
                stream.SkipWhitespace();
        }

        if (tracks.Count == 0 || stream.Peek().Type != CssTokenType.EOF)
        {
            result = Array.Empty<TTrack>();
            return false;
        }

        result = tracks;
        return true;
    }

    internal bool TryMatchRepeat(CssTokenStream stream, out TTrack result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();
        if (RepeatKeyword.TryMatch(stream, out _) &&
            MatchPunctuation(stream, CssTokenType.LParen) &&
            TryReadCount(stream, out var count) &&
            MatchPunctuation(stream, CssTokenType.Comma))
        {
            // A repeat pattern accepts single tracks only and at most one comma after each.
            var pattern = new List<TTrack>();
            while (TryMatchTrack(stream, out var track))
            {
                pattern.Add(track);
                stream.SkipWhitespace();
                if (stream.Match(CssTokenType.Comma, out _))
                    stream.SkipWhitespace();
            }

            if (pattern.Count > 0 && stream.Match(CssTokenType.RParen, out _))
            {
                result = repeat(count, pattern);
                return true;
            }
        }

        stream.Reset(mark);
        result = null!;
        return false;
    }

    private static bool TryReadCount(CssTokenStream stream, out int count)
    {
        count = 0;
        if (!Number.TryMatch(stream, out var value) ||
            value < 1 || value > int.MaxValue || value != Math.Truncate(value))
            return false;

        count = (int)value;
        return true;
    }

    private static bool MatchPunctuation(CssTokenStream stream, CssTokenType type)
    {
        stream.SkipWhitespace();
        if (!stream.Match(type, out _))
            return false;
        stream.SkipWhitespace();
        return true;
    }

    internal bool TryMatchTrack(CssTokenStream stream, out TTrack result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();
        if (AutoKeyword.TryMatch(stream, out _))
        {
            result = auto();
            return true;
        }

        if (Number.TryMatch(stream, out var number))
        {
            var next = stream.Peek();
            if (next.Type == CssTokenType.Ident &&
                string.Equals(next.Value, "fr", StringComparison.OrdinalIgnoreCase))
            {
                stream.Consume();
                result = fraction(number);
                return true;
            }

            if (next.Type == CssTokenType.Ident && next.Value.ToLowerInvariant() is "em" or "rem" or "px")
            {
                stream.Consume();
                result = length(LengthValue.FromUnits(next.Value, number));
                return true;
            }

            if (next.Type == CssTokenType.Delim && next.Value == "%")
            {
                stream.Consume();
                result = length(LengthValue.FromPercentage(number));
                return true;
            }

            var rounded = Math.Round(number);
            if (rounded <= int.MaxValue)
            {
                result = fixedTrack((int)Math.Max(1, rounded));
                return true;
            }
        }

        stream.Reset(mark);
        result = null!;
        return false;
    }
}

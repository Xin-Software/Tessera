using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Grid;

public sealed class TrackNode : ICssParsingNode<GridTemplateColumns.GridTrack>
{
    private readonly NumberNode _numberNode = new();

    public bool TryMatch(CssTokenStream stream, out GridTemplateColumns.GridTrack result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();

        // auto
        if (new IdentNode("auto").TryMatch(stream, out _))
        {
            result = new GridTemplateColumns.AutoTrack();
            return true;
        }

        // number [fr]?
        if (_numberNode.TryMatch(stream, out var number))
        {
            var next = stream.Peek();
            if (next.Type == CssTokenType.Ident &&
                string.Equals(next.Value, "fr", StringComparison.OrdinalIgnoreCase))
            {
                stream.Consume(); // consume 'fr'
                result = new GridTemplateColumns.FractionTrack(number);
                return true;
            }

            if (next.Type == CssTokenType.Ident && next.Value.ToLowerInvariant() is "em" or "rem" or "px")
            {
                stream.Consume();
                result = new GridTemplateColumns.LengthTrack(LengthValue.FromUnits(next.Value, number));
                return true;
            }
            if (next.Type == CssTokenType.Delim && next.Value == "%")
            {
                stream.Consume();
                result = new GridTemplateColumns.LengthTrack(LengthValue.FromPercentage(number));
                return true;
            }

            // plain number: treat as a fixed track
            var rounded = Math.Round(number);
            if (rounded > int.MaxValue)
            {
                stream.Reset(mark);
                result = null!;
                return false;
            }

            result = new GridTemplateColumns.FixedTrack((int)Math.Max(1, rounded));
            return true;
        }

        stream.Reset(mark);
        result = null!;
        return false;
    }
}
using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Grid;

namespace Tessera.Css;

public static class CssGridTemplateColumnParser
{
    public static bool TryParse(string? input, out IReadOnlyList<GridTemplateColumns.GridTrack> gridTracks)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            gridTracks = Array.Empty<GridTemplateColumns.GridTrack>();
            return false;
        }

        var tokens = CssValueLexer.Tokenize(input);
        var stream = new CssTokenStream(tokens);
        var node = new GridTemplateColumnsNode();

        return node.TryMatch(stream, out gridTracks);
    }
}
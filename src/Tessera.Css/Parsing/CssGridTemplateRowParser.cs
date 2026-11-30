using Tessera.Css.Models;
using Tessera.Css.Models.Nodes.Grid;

namespace Tessera.Css;

public static class CssGridTemplateRowParser
{
    public static bool TryParse(string? input, out IReadOnlyList<GridTemplateRows.GridTrack> gridTracks)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            gridTracks = Array.Empty<GridTemplateRows.GridTrack>();
            return false;
        }

        var tokens = CssValueLexer.Tokenize(input);
        var stream = new CssTokenStream(tokens);
        var node = new GridTemplateRowsNode();

        return node.TryMatch(stream, out gridTracks);
    }
}

using Tessera.Core;
using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Color;

public sealed class NamedColorNode : ICssParsingNode<RgbaColor>
{
    private static readonly Dictionary<string, RgbaColor> _colors = 
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["black"]       = new RgbaColor(0, 0, 0),
            ["white"]       = new RgbaColor(255, 255, 255),
            ["red"]         = new RgbaColor(255, 0, 0),
            ["green"]       = new RgbaColor(0, 128, 0),
            ["blue"]        = new RgbaColor(0, 0, 255),
            ["yellow"]      = new RgbaColor(255, 255, 0),
            ["cyan"]        = new RgbaColor(0, 255, 255),
            ["magenta"]     = new RgbaColor(255, 0, 255),
            ["gray"]        = new RgbaColor(128, 128, 128),
            ["grey"]        = new RgbaColor(128, 128, 128),
            ["lightgray"]   = new RgbaColor(211, 211, 211),
            ["lightgrey"]   = new RgbaColor(211, 211, 211),
            ["darkgray"]    = new RgbaColor(169, 169, 169),
            ["darkgrey"]    = new RgbaColor(169, 169, 169),
            ["transparent"] = new RgbaColor(0, 0, 0, 0)
        };

    internal static bool TryParse(string text, out RgbaColor color) =>
        _colors.TryGetValue(text, out color);

    public bool TryMatch(CssTokenStream stream, out RgbaColor result)
    {
        var mark = stream.Mark();
        var token = stream.Peek();

        if (token.Type == CssTokenType.Ident &&
            TryParse(token.Value, out var color))
        {
            stream.Consume();
            result = color;
            return true;
        }

        stream.Reset(mark);
        result = default;
        return false;
    }
}
using Tessera.Core;
using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Color;

public sealed class ColorNode : ICssParsingNode<RgbaColor>
{
    private readonly VarFunctionColorNode _varFunctionColorNode;
    private static readonly NamedColorNode _namedColorNode = new();
    private static readonly HexColorNode _hexColorNode = new();
    private static readonly RgbFunctionColorNode _rgbFunctionColorNode = new();

    public ColorNode(Func<string, string?>? varResolver = null, int depth = 0)
    {
        _varFunctionColorNode = new VarFunctionColorNode(varResolver, depth);
    }

    public bool TryMatch(CssTokenStream stream, out RgbaColor result)
    {
        var mark = stream.Mark();

        if (_varFunctionColorNode.TryMatch(stream, out result))
        {
            return true;
        }

        if (_namedColorNode.TryMatch(stream, out result))
        {
            return true;
        }

        if (_hexColorNode.TryMatch(stream, out result))
        {
            return true;
        }

        if (_rgbFunctionColorNode.TryMatch(stream, out result))
        {
            return true;
        }
        
        stream.Reset(mark);
        result = default;
        return false;
    }
}
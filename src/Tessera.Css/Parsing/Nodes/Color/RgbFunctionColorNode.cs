using Tessera.Core;
using Tessera.Core.Values;
using Tessera.Css.Models.Nodes.Common;

namespace Tessera.Css.Models.Nodes.Color;

public sealed class RgbFunctionColorNode : ICssParsingNode<RgbaColor>
{
    private static readonly IdentNode Rgb = new("rgb");
    private static readonly IdentNode Rgba = new("rgba");
    private readonly NumberNode _numberNode = new();

    public bool TryMatch(CssTokenStream stream, out RgbaColor result)
    {
        var mark = stream.Mark();
        stream.SkipWhitespace();

        // rgb / rgba
        if (!Rgb.TryMatch(stream, out _) && !Rgba.TryMatch(stream, out _))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        stream.SkipWhitespace();

        if (!stream.Match(CssTokenType.LParen, out _))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        stream.SkipWhitespace();

        if (!TryReadComponent(stream, out var r) ||
            !TryReadSeparator(stream) ||
            !TryReadComponent(stream, out var g) ||
            !TryReadSeparator(stream) ||
            !TryReadComponent(stream, out var b))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        byte a = 255;

        if (TryReadSeparator(stream) && !TryReadAlpha(stream, out a))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        stream.SkipWhitespace();

        if (!stream.Match(CssTokenType.RParen, out _))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        result = new RgbaColor(r, g, b, a);
        return true;
    }

    private bool TryReadComponent(CssTokenStream stream, out byte component)
    {
        if (!_numberNode.TryMatch(stream, out var value))
        {
            component = 0;
            return false;
        }

        value = Math.Clamp(value, 0, 255);
        component = (byte)Math.Round(value);
        return true;
    }

    private bool TryReadAlpha(CssTokenStream stream, out byte alpha)
    {
        if (!_numberNode.TryMatch(stream, out var value))
        {
            alpha = 255;
            return false;
        }

        alpha = (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);
        return true;
    }

    private static bool TryReadSeparator(CssTokenStream stream)
    {
        stream.SkipWhitespace();
        var token = stream.Peek();
        if (token.Type != CssTokenType.Comma && !(token.Type == CssTokenType.Delim && token.Value == "/"))
            return false;

        stream.Consume();
        stream.SkipWhitespace();
        return true;
    }
}

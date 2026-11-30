using Tessera.Core;
using Tessera.Core.Values;

namespace Tessera.Css.Models.Nodes.Color;

/// <summary>
/// Parses CSS custom property color references via var(--name[, fallback]).
/// Resolution is provided by a caller-supplied resolver delegate.
/// </summary>
public sealed class VarFunctionColorNode : ICssParsingNode<RgbaColor>
{
    private readonly Func<string, string?>? _varResolver;
    private readonly int _depth;

    public VarFunctionColorNode(Func<string, string?>? varResolver, int depth)
    {
        _varResolver = varResolver;
        _depth = depth;
    }

    public bool TryMatch(CssTokenStream stream, out RgbaColor result)
    {
        var mark = stream.Mark();

        // var(
        if (!TryMatchIdent(stream, "var"))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        ConsumeWhitespace(stream);

        if (!stream.Match(CssTokenType.LParen, out _))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        ConsumeWhitespace(stream);

        // Read name up to ',' or ')'
        var name = ReadUntil(stream, stopOnComma: true, stopOnRParen: true).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        ConsumeWhitespace(stream);

        string? fallback = null;
        if (stream.Match(CssTokenType.Comma, out _))
        {
            ConsumeWhitespace(stream);
            fallback = ReadUntil(stream, stopOnComma: false, stopOnRParen: true).Trim();
            ConsumeWhitespace(stream);
        }

        if (!stream.Match(CssTokenType.RParen, out _))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        var resolved = _varResolver?.Invoke(name);
        if (string.IsNullOrWhiteSpace(resolved))
            resolved = fallback;

        if (string.IsNullOrWhiteSpace(resolved))
        {
            stream.Reset(mark);
            result = default;
            return false;
        }

        // Re-parse the resolved value as a color (and allow nested var() with a depth limit).
        if (Tessera.Css.Parsing.CssColorParser.TryParseInternal(resolved, _varResolver, _depth + 1, out result))
            return true;

        stream.Reset(mark);
        result = default;
        return false;
    }

    private static void ConsumeWhitespace(CssTokenStream stream)
    {
        while (stream.Peek().Type == CssTokenType.Whitespace)
            stream.Consume();
    }

    private static bool TryMatchIdent(CssTokenStream stream, string ident)
    {
        var token = stream.Peek();
        if (token.Type != CssTokenType.Ident)
            return false;

        if (!token.Value.Equals(ident, StringComparison.OrdinalIgnoreCase))
            return false;

        stream.Consume();
        return true;
    }

    private static string ReadUntil(CssTokenStream stream, bool stopOnComma, bool stopOnRParen)
    {
        // Reconstruct the argument by concatenating token values, dropping whitespace.
        // This works with the current lexer where "--foo" tokenizes as "-" "-" "foo".
        var parts = new List<string>();

        int depth = 0;
        while (true)
        {
            var t = stream.Peek();

            if (t.Type == CssTokenType.EOF)
                break;

            if (depth == 0 && stopOnComma && t.Type == CssTokenType.Comma)
                break;

            if (depth == 0 && stopOnRParen && t.Type == CssTokenType.RParen)
                break;

            if (t.Type == CssTokenType.LParen) depth++;
            if (t.Type == CssTokenType.RParen) depth--;
            stream.Consume();

            if (t.Type == CssTokenType.Whitespace)
                continue;

            parts.Add(t.Value);
        }

        return string.Concat(parts);
    }
}

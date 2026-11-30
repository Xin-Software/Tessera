using System.Text;

namespace Tessera.Css.Models;

public static class CssValueLexer
{
    public static IReadOnlyList<CssToken> Tokenize(string value)
    {
        var tokens = new List<CssToken>();
        var span = value.AsSpan();
        var i = 0;

        while (i < span.Length)
        {
            var ch = span[i];
            var start = i;

            var token = ch switch
            {
                _ when char.IsWhiteSpace(ch) => ConsumeWhitespace(span, ref i, value, start),
                _ when char.IsLetter(ch) => ConsumeIdentifier(span, ref i, value, start),
                _ when char.IsDigit(ch) => ConsumeNumber(span, ref i, value, start),
                '.' when i + 1 < span.Length && char.IsDigit(span[i + 1]) => ConsumeNumber(span, ref i, value, start),
                '(' => new CssToken(CssTokenType.LParen, Advance(ref i, "(")),
                ')' => new CssToken(CssTokenType.RParen, Advance(ref i, ")")),
                ',' => new CssToken(CssTokenType.Comma, Advance(ref i, ",")),
                _ => new CssToken(CssTokenType.Delim, Advance(ref i, ch.ToString()))
            };

            tokens.Add(token);
        }

        tokens.Add(new CssToken(CssTokenType.EOF, string.Empty));
        return tokens;
    }

    private static CssToken ConsumeWhitespace(ReadOnlySpan<char> span, ref int i, string value, int start)
    {
        while (i < span.Length && char.IsWhiteSpace(span[i])) i++;
        return new CssToken(CssTokenType.Whitespace, value[start..i]);
    }

    private static CssToken ConsumeIdentifier(ReadOnlySpan<char> span, ref int i, string value, int start)
    {
        while (i < span.Length && (char.IsLetterOrDigit(span[i]) || span[i] is '-' or '_')) i++;
        return new CssToken(CssTokenType.Ident, value[start..i]);
    }

    private static CssToken ConsumeNumber(ReadOnlySpan<char> span, ref int i, string value, int start)
    {
        i++;
        while (i < span.Length && (char.IsDigit(span[i]) || span[i] == '.')) i++;
        return new CssToken(CssTokenType.Number, value[start..i]);
    }

    private static string Advance(ref int i, string text)
    {
        i++;
        return text;
    }
}

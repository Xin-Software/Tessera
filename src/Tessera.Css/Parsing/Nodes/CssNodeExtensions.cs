namespace Tessera.Css.Models.Nodes;

public static class CssNodeExtensions
{
    public static void SkipWhitespace(this CssTokenStream stream)
    {
        while (stream.Peek().Type == CssTokenType.Whitespace)
        {
            stream.Consume();
        }
    }
}
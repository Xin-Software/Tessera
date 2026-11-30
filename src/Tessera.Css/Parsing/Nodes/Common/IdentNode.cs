namespace Tessera.Css.Models.Nodes.Common;

public sealed class IdentNode : ICssParsingNode<string>
{
    private readonly string _expected;

    public IdentNode(string expected)
    {
        _expected = expected;
    }

    public bool TryMatch(CssTokenStream stream, out string result)
    {
        var mark = stream.Mark();
        var token = stream.Peek();

        if (token.Type == CssTokenType.Ident &&
            string.Equals(token.Value, _expected, StringComparison.OrdinalIgnoreCase))
        {
            stream.Consume();
            result = token.Value;
            return true;
        }

        stream.Reset(mark);
        result = string.Empty;
        return false;
    }
}
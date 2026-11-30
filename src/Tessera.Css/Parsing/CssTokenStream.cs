namespace Tessera.Css.Models;

public sealed class CssTokenStream
{
    private readonly IReadOnlyList<CssToken> _tokens;
    private int _index;

    public CssTokenStream(IReadOnlyList<CssToken> tokens)
    {
        _tokens = tokens;
        _index = 0;
    }

    public CssToken Peek(int offset = 0)
    {
        var idx = _index + offset;

        if (idx >= _tokens.Count)
        {
            return new CssToken(CssTokenType.EOF, string.Empty);
        }

        return _tokens[idx];
    }

    public CssToken Consume()
    {
        var token = Peek();

        if (_index < _tokens.Count)
        {
            _index++;
        }

        return token;
    }

    public bool Match(CssTokenType type, out CssToken token)
    {
        token = Peek();

        if (token.Type == type)
        {
            Consume();
            return true;
        }

        return false;
    }

    public int Mark() => _index;

    public void Reset(int mark) => _index = mark;
}
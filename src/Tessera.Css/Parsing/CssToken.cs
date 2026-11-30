namespace Tessera.Css.Models;

public readonly struct CssToken
{
    public CssTokenType Type { get; }
    public string Value { get; }

    public CssToken(CssTokenType type, string value)
    {
        Type = type;
        Value = value;
    }

    public override string ToString() => $"({Type}) '{Value}'";
}

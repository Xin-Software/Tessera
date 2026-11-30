namespace Tessera.Css.Style.Declarations;

/// <summary>
/// Engine-agnostic source of CSS property values.
/// Values are returned as raw CSS strings (e.g. "10px", "rgb(1,2,3)", "var(--x)").
/// </summary>
public interface IStyleDeclarationSource
{
    string? Get(string propertyName);
}

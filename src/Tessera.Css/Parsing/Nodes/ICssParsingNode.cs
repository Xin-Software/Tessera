namespace Tessera.Css.Models;

public interface ICssParsingNode<T>
{
    bool TryMatch(CssTokenStream tokens, out T result);
}
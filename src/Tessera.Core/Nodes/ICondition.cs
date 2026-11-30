namespace Tessera.Core.Nodes;

/// <summary>
/// Predicate that can inspect the current property context to decide if a rule applies.
/// </summary>
public interface ICondition
{
    bool Matches(IPropertyContext context);
}

namespace Tessera.Core.Nodes;

/// <summary>
/// Provides access to arbitrary state used when evaluating property conditions.
/// Typical implementation wraps a node world or an ambient state bag.
/// </summary>
public interface IPropertyContext
{
    bool TryGet<T>(out T value);
}

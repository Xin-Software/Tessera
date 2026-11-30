using System.Collections.ObjectModel;

namespace Tessera.Core.Nodes;

public interface IAmbientPropertyContext : IPropertyContext;

public sealed class AmbientPropertyContext : IAmbientPropertyContext
{
    private readonly IReadOnlyDictionary<Type, object> _components;

    public AmbientPropertyContext(IReadOnlyDictionary<Type, object> components)
    {
        _components = components;
    }

    public static AmbientPropertyContext Empty { get; } = new(ReadOnlyDictionary<Type, object>.Empty);

    public bool TryGet<T>(out T value)
    {
        if (_components.TryGetValue(typeof(T), out var component))
        {
            value = (T)component;
            return true;
        }

        value = default!;
        return false;
    }
}
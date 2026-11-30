using System;

namespace Tessera.Core.Nodes;

public interface IPropertyResolver
{
    TProps? Resolve<TProps, TPatch>(Node node)
        where TProps : IPropertySetType<TProps, TPatch>
        where TPatch : IPropertyPatch<TProps, TPatch>;
}

public sealed class PropertyResolver : IPropertyResolver
{
    private readonly IAmbientPropertyContext _ambient;

    public PropertyResolver(IAmbientPropertyContext ambient)
    {
        _ambient = ambient ?? throw new ArgumentNullException(nameof(ambient));
    }

    // TODO: Add caching here if needed
    public TProps? Resolve<TProps, TPatch>(Node node)
        where TProps : IPropertySetType<TProps, TPatch>
        where TPatch : IPropertyPatch<TProps, TPatch>
    {
        if (!node.TryGet<PropertySet<TProps, TPatch>>(out var propSet))
            return default;

        ReadOnlySpan<PropertyConditionalRule<TProps, TPatch>> rules = default;
        if (node.TryGet<PropertyRules<TProps, TPatch>>(out var propRules))
            rules = propRules.Rules;

        var context = new NodePropertyContext(node, _ambient);
        return propSet.Resolve(context, rules);
    }

    private readonly struct NodePropertyContext : IPropertyContext
    {
        private readonly Node _node;
        private readonly IPropertyContext _ambient;

        public NodePropertyContext(Node node, IPropertyContext ambient)
        {
            _node = node;
            _ambient = ambient;
        }

        public bool TryGet<T>(out T value)
        {
            if (_node.TryGet(out value))
                return true;

            if (_ambient.TryGet(out value))
                return true;

            value = default!;
            return false;
        }
    }
}
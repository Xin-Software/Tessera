using Tessera.Core.BoxModel;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout;

internal static class LayoutPropertyResolver
{
    /// <summary>
    /// Returns resolved layout props, using a cached snapshot when possible.
    /// Mutates the node only when the computed version differs.
    /// </summary>
    public static ResolvedLayoutProps GetResolved(Node node, in LayoutContext ctx)
    {
        if (TryGetCached(node, ctx.LayoutPropsContextVersion, out var cached))
            return cached;

        if (ctx.Measurements is { } measurements &&
            (ctx.PropertyResolver is not PropertyResolver || node.Has<PropertyRules<LayoutProps, LayoutPropsPatch>>()))
        {
            measurements.BeforeCallback();
        }

        var props = ctx.PropertyResolver.Resolve<LayoutProps, LayoutPropsPatch>(node) ?? LayoutProps.Default;
        var snapshot = ResolvedLayoutProps.From(props);
        var version = ComputeVersion(node, ctx.LayoutPropsContextVersion);

        node.Set(new CachedResolvedLayoutProps(snapshot, version));
        return snapshot;
    }

    private static bool TryGetCached(Node node, int contextVersion, out ResolvedLayoutProps props)
    {
        if (node.TryGet(out CachedResolvedLayoutProps cached))
        {
            var currentVersion = ComputeVersion(node, contextVersion);
            if (cached.Version == currentVersion)
            {
                props = cached.Props;
                return true;
            }
        }

        props = default;
        return false;
    }

    private static int ComputeVersion(Node node, int contextVersion)
    {
        // Simple, cheap version: hash context version with presence of property set and rules versions if present.
        var hash = 17;
        hash = (hash * 31) + contextVersion;

        if (node.TryGet<PropertySet<LayoutProps, LayoutPropsPatch>>(out _))
            hash = (hash * 31) ^ typeof(PropertySet<LayoutProps, LayoutPropsPatch>).GetHashCode();

        if (node.TryGet<PropertyRules<LayoutProps, LayoutPropsPatch>>(out _))
            hash = (hash * 31) ^ typeof(PropertyRules<LayoutProps, LayoutPropsPatch>).GetHashCode();

        return hash;
    }
}

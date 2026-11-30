namespace Tessera.Core.Nodes;

public interface IPropertyPatch<TProps, TPatch>
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>
{
    /// <summary>
    /// Combine two patches of the same domain, with <paramref name="other"/> taking precedence.
    /// </summary>
    TPatch Merge(TPatch other);

    /// <summary>
    /// Apply the patch to a fully-materialized property set.
    /// </summary>
    TProps ApplyTo(TProps baseline);
}

public interface IPropertySetType<TProps, TPatch>
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>
{
    static abstract TProps Default { get; }

    /// <summary>
    /// Apply a patch to this property set, producing a new set.
    /// </summary>
    TProps ApplyPatch(TPatch patch);
}

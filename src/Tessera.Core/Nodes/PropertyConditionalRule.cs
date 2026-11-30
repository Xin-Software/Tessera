namespace Tessera.Core.Nodes;

public readonly record struct PropertyConditionalRule<TProps, TPatch>(
    ICondition Condition,
    int Priority,
    TPatch Patch
)
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>;

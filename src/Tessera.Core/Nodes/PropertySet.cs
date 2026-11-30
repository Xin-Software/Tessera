namespace Tessera.Core.Nodes;

public sealed record PropertySet<TProps, TPatch>(TProps Base)
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>
{
    public static PropertySet<TProps, TPatch> FromPatch(TPatch patch)
        => new(TProps.Default.ApplyPatch(patch));

    public TProps Resolve(IPropertyContext context, ReadOnlySpan<PropertyConditionalRule<TProps, TPatch>> rules)
    {
        var result = Base;
        for (var i = 0; i < rules.Length; i++)
        {
            ref readonly var rule = ref rules[i];
            if (!rule.Condition.Matches(context))
                continue;

            result = result.ApplyPatch(rule.Patch);
        }

        return result;
    }
}
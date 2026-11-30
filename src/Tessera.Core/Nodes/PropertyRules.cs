namespace Tessera.Core.Nodes;

public sealed class PropertyRules<TProps, TPatch>
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>
{
    private PropertyConditionalRule<TProps, TPatch>[] _rules;

    public PropertyRules(IEnumerable<PropertyConditionalRule<TProps, TPatch>>? rules = null)
    {
        _rules = Array.Empty<PropertyConditionalRule<TProps, TPatch>>();
        if (rules is not null)
            Reset(rules);
    }

    public ReadOnlySpan<PropertyConditionalRule<TProps, TPatch>> Rules => _rules;

    public void Reset(IEnumerable<PropertyConditionalRule<TProps, TPatch>> rules)
    {
        if (rules is null) throw new ArgumentNullException(nameof(rules));

        var arr = rules as PropertyConditionalRule<TProps, TPatch>[] ?? rules.ToArray();
        Array.Sort(arr, static (a, b) => a.Priority.CompareTo(b.Priority));
        _rules = arr.Length == 0 ? Array.Empty<PropertyConditionalRule<TProps, TPatch>>() : arr;
    }

    public void Add(PropertyConditionalRule<TProps, TPatch> rule)
    {
        var len = _rules.Length;
        Array.Resize(ref _rules, len + 1);
        _rules[len] = rule;
        Array.Sort(_rules, static (a, b) => a.Priority.CompareTo(b.Priority));
    }

    public static PropertyRules<TProps, TPatch> Build(Action<PropertyRulesBuilder<TProps, TPatch>> configure)
    {
        if (configure is null) throw new ArgumentNullException(nameof(configure));
        var builder = new PropertyRulesBuilder<TProps, TPatch>();
        configure(builder);
        return builder.Build();
    }
}

public sealed class PropertyRulesBuilder<TProps, TPatch>
    where TProps : IPropertySetType<TProps, TPatch>
    where TPatch : IPropertyPatch<TProps, TPatch>
{
    private readonly List<PropertyConditionalRule<TProps, TPatch>> _rules = new();

    public PropertyRulesBuilder<TProps, TPatch> Add(ICondition condition, TPatch patch, int priority = 0)
    {
        if (condition is null) throw new ArgumentNullException(nameof(condition));
        _rules.Add(new PropertyConditionalRule<TProps, TPatch>(condition, priority, patch));
        return this;
    }

    public PropertyRulesBuilder<TProps, TPatch> Add(PropertyConditionalRule<TProps, TPatch> rule)
    {
        _rules.Add(rule);
        return this;
    }

    public PropertyRules<TProps, TPatch> Build()
        => new(_rules);
}

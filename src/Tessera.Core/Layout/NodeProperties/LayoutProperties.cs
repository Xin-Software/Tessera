using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;

namespace Tessera.Core.Layout.NodeProperties;

public sealed record LayoutProps(
    Margin Margin,
    Border Border,
    Padding Padding
) : IPropertySetType<LayoutProps, LayoutPropsPatch>
{
    public static LayoutProps Default => new(
        Margin: Margin.None,
        Border: Border.None,
        Padding: Padding.None
    );

    public LayoutProps ApplyPatch(LayoutPropsPatch patch)
        => patch.ApplyTo(this);
}

public sealed record LayoutPropsPatch(
    Optional<Margin> Margin = default,
    Optional<Border> Border = default,
    Optional<Padding> Padding = default
) : IPropertyPatch<LayoutProps, LayoutPropsPatch>
{
    public static LayoutPropsPatch Default => new();

    public LayoutPropsPatch Merge(LayoutPropsPatch patch)
        => new(
            Margin: patch.Margin.HasValue ? patch.Margin : Margin,
            Border: patch.Border.HasValue ? patch.Border : Border,
            Padding: patch.Padding.HasValue ? patch.Padding : Padding
        );

    public LayoutProps ApplyTo(LayoutProps baseline)
        => new(
            Margin: Margin.GetValueOr(baseline.Margin),
            Border: Border.GetValueOr(baseline.Border),
            Padding: Padding.GetValueOr(baseline.Padding)
        );
}
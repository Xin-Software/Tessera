using Tessera.Core.Geometry;
using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;
using Tessera.Core.Layout.NodeProperties;

namespace Tessera.Core.Layout;

/// <summary>
/// Marker/component indicating a node participates in layout.
/// Holds both the element adapter and the layout definition.
/// </summary>
public readonly record struct LayoutNodeComponent(ILayoutElement Element, ILayoutDefinition Layout);

/// <summary>
/// Last arranged bounds for a node.
/// </summary>
public readonly record struct LayoutBoxComponent(Rectangle Bounds, Rectangle ContentBounds);

/// <summary>
/// Resolved layout properties (padding, border, margin) after applying property rules.
/// Guaranteed non-null values for algorithms to consume.
/// </summary>
public readonly record struct ResolvedLayoutProps(Margin Margin, Border Border, Padding Padding)
{
	public static ResolvedLayoutProps From(LayoutProps props)
		=> new(
			props.Margin,
			props.Border,
			props.Padding);

	public static ResolvedLayoutProps Default { get; } = new(BoxModel.Margin.None, BoxModel.Border.None, BoxModel.Padding.None);
}

/// <summary>
/// Cached resolved layout properties with a version stamp to avoid redundant recomputation.
/// </summary>
public readonly record struct CachedResolvedLayoutProps(ResolvedLayoutProps Props, int Version);

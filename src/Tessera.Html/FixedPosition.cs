using AngleSharp.Css.Dom;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Values;
using Tessera.Css;

namespace Tessera.Html;

// Each fixed box starts a stacking context. A nested box uses viewport coordinates
// while its paint order stays within its parent's stacking context.
internal sealed record FixedPosition(string Left, string Right, string Top, string Bottom, int ZIndex)
{
    public static FixedPosition? Read(ICssStyleDeclaration css) => css.GetPropertyValue("position") == "fixed"
        ? new(css.GetPropertyValue("left"), css.GetPropertyValue("right"), css.GetPropertyValue("top"),
            css.GetPropertyValue("bottom"), int.TryParse(css.GetPropertyValue("z-index"), out int z) ? z : 0)
        : null;

    public Rectangle Bounds(Node node, SizedBox box, Size viewport, LayoutContext layout)
    {
        int? Offset(string value, bool vertical)
        {
            bool negative = value.StartsWith('-');
            if (!CssWidthParser.TryParse(negative ? value[1..] : value, out var length) || length.IsAuto) return null;
            int cells = length.Resolve(vertical ? viewport.Height : viewport.Width, vertical, layout.UnitConverter);
            return negative ? -cells : cells;
        }
        int? left = Offset(Left, false), right = Offset(Right, false);
        int? top = Offset(Top, true), bottom = Offset(Bottom, true);
        var limit = box.Resolve(node, viewport, layout);
        int availableWidth = box.Width.IsAuto
            ? Math.Max(0, viewport.Width - left.GetValueOrDefault() - right.GetValueOrDefault())
            : limit.Width;
        var measured = box.ImagePixels.HasValue ? limit : layout.Engine.Measure(layout, node, new Size(availableWidth, limit.Height));
        int width = box.Width.IsAuto ? measured.Width : limit.Width;
        int height = box.Height.IsAuto ? measured.Height : limit.Height;
        if (box.ImagePixels is null && box.Width.IsAuto && left.HasValue && right.HasValue) width = availableWidth;
        if (box.ImagePixels is null && box.Height.IsAuto && top.HasValue && bottom.HasValue)
            height = Math.Max(0, viewport.Height - top.Value - bottom.Value);
        return Rectangle.New(left ?? (right.HasValue ? viewport.Width - right.Value - width : 0),
            top ?? (bottom.HasValue ? viewport.Height - bottom.Value - height : 0), width, height);
    }
}

internal sealed record FixedBox(Node Node, SizedBox Size, FixedPosition Position, List<FixedBox> Children)
{
    // Allocate layer numbers in paint order, so even an extreme authored z-index
    // cannot put a descendant above the next sibling stacking context.
    public void Arrange(Node root, Size viewport, LayoutContext layout, ref int nextLayer)
    {
        root.AddChild(Node);
        layout.Engine.ArrangeSubtree(layout, Node, Position.Bounds(Node, Size, viewport, layout));
        int backgroundLayer = nextLayer++;
        var ordered = Children.OrderBy(child => child.Position.ZIndex).ToArray();
        foreach (var child in ordered)
            if (child.Position.ZIndex < 0) child.Arrange(root, viewport, layout, ref nextLayer);
        int contentLayer = ordered.Length > 0 && ordered[0].Position.ZIndex < 0 ? nextLayer++ : backgroundLayer;
        Node.Set(new ZIndexComponent(backgroundLayer));
        foreach (var child in Node.Children) SetLayer(child, contentLayer);
        foreach (var child in ordered)
            if (child.Position.ZIndex >= 0) child.Arrange(root, viewport, layout, ref nextLayer);
    }

    private static void SetLayer(Node node, int layer)
    {
        node.Set(new ZIndexComponent(layer));
        foreach (var child in node.Children) SetLayer(child, layer);
    }
}

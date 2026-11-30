using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;
using Tessera.Core.Surface;

namespace Tessera.Core.Rendering;

/// <summary>
/// Pure renderer: consumes arranged nodes (via <see cref="LayoutBoxComponent"/>) and produces buffers.
/// Does not run layout.
/// </summary>
public sealed class RenderTreeEngine
{
    public LayeredCellBuffer RenderToLayers(RenderTree tree, in RenderContext context)
        => RenderToLayers(tree, in context, region: null);

    public CellBuffer Render(RenderTree tree, in RenderContext context)
        => RenderToLayers(tree, in context).MergeDown();

    internal CellBuffer RenderRegion(RenderTree tree, in RenderContext context, Rectangle region)
        => RenderToLayers(tree, in context, region).MergeDown();

    internal CellBuffer RenderForScene(RenderTree tree, in RenderContext context, Rectangle? region)
        => RenderToLayers(tree, in context, region).MergeDownForScene();

    private LayeredCellBuffer RenderToLayers(RenderTree tree, in RenderContext context, Rectangle? region)
    {
        ArgumentNullException.ThrowIfNull(tree);

        var layers = new LayeredCellBuffer(
            region?.Width ?? context.Viewport.Width,
            region?.Height ?? context.Viewport.Height);
        RenderSubtree(tree.Root, in context, layers, region);
        return layers;
    }

    private void RenderSubtree(Node node, in RenderContext context, LayeredCellBuffer layers, Rectangle? region)
    {
        if (!node.TryGet<LayoutBoxComponent>(out var box))
            return;

        if (!box.Bounds.Intersects(context.Clip))
            return;

        // Content can extend beyond the layout bounds and include visible descendants.
        if (region is { } dirtyRegion &&
            !box.Bounds.Intersects(dirtyRegion) &&
            !box.ContentBounds.Intersects(dirtyRegion))
            return;

        var nodeZ = node.TryGet<ZIndexComponent>(out var z) ? z.Value : 0;

        if (!node.TryGet<NodeRenderComponent>(out var renderComponent))
        {
            return;
        }

        var bounds = box.Bounds;
        var contentBounds = box.ContentBounds;

        var boundsClipAbs = bounds.GetIntersection(context.Clip);
        if (boundsClipAbs.Width <= 0 || boundsClipAbs.Height <= 0)
            return;

        var boundsClipLocal = Translate(boundsClipAbs, -bounds.X, -bounds.Y);

        var contentClipAbs = contentBounds.GetIntersection(context.Clip);
        var contentClipLocal = (contentClipAbs.Width <= 0 || contentClipAbs.Height <= 0)
            ? Rectangle.Empty
            : Translate(contentClipAbs, -bounds.X, -bounds.Y);

        // Renderers use the same logical clip as a full redraw. Only command execution clips to the region.
        var recording = new RenderCommandSink(contentClipLocal, boundsClipLocal);
        renderComponent.Renderer.Render(in context, node, in box, recording);
        if (recording.Commands.Count > 0)
        {
            var nodeLayer = layers.GetLayer(nodeZ);
            var originX = region?.X ?? 0;
            var originY = region?.Y ?? 0;
            var boundsClip = boundsClipAbs;
            var contentClip = contentClipAbs;
            if (region is { } target)
            {
                boundsClip = Translate(boundsClipAbs.GetIntersection(target), -originX, -originY);
                contentClip = Translate(contentClipAbs.GetIntersection(target), -originX, -originY);
            }

            var sink = new CellBufferRenderCommandSink(
                nodeLayer, boundsClip, contentClip, context.Viewport, context.UnitConverter);
            RenderCommandExecutor.Execute(recording.Commands, sink, bounds.X - originX, bounds.Y - originY);
        }

        // Default clip for children: parent's content bounds intersected with current clip.
        var childClip = context.Clip.GetIntersection(box.ContentBounds);
        if (region is { } targetRegion && !childClip.Intersects(targetRegion))
            return;

        var childContext = context with { Clip = childClip };

        foreach (var child in node.Children)
        {
            RenderSubtree(child, in childContext, layers, region);
        }
    }

	private static Rectangle Translate(Rectangle r, int dx, int dy)
		=> new(r.X + dx, r.Y + dy, r.Width, r.Height);
}

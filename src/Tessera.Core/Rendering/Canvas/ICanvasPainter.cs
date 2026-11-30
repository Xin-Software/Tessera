using Tessera.Core.Layout;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering.NodeProperties;

namespace Tessera.Core.Rendering.Canvas;

public interface ICanvasPainter
{
    void Paint(in CanvasPaintContext context, CanvasCommandList commands);
}

public readonly record struct CanvasPaintContext(
    Node Node,
    in LayoutBoxComponent LayoutBox,
    in RenderContext RenderContext,
    NodePropertyContext NodeContext,
    RenderProps RenderProps)
{
    public int Width => LayoutBox.ContentBounds.Width;
    public int Height => LayoutBox.ContentBounds.Height;
}

using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Text;

namespace Tessera.Core.Rendering;

public sealed class DefaultNodeRenderer : INodeRenderer
{
	public static DefaultNodeRenderer Instance { get; } = new();

	private DefaultNodeRenderer()
	{
	}

	public void Render(
		in RenderContext context,
		Node node,
		in LayoutBoxComponent layoutBox,
		IRenderCommandSink sink)
	{
		var renderProps = context.PropertyResolver.Resolve<RenderProps, RenderPropsPatch>(node) ?? RenderProps.Default;

		RenderBackground(renderProps, in layoutBox, sink);
		RenderContent(renderProps, node, in layoutBox, in context, sink);
		RenderBorder(renderProps, in layoutBox, sink);
	}

	private void RenderBackground(
		RenderProps renderProps,
		in LayoutBoxComponent layoutBox,
		IRenderCommandSink sink)
    {
		var bg = renderProps.BackgroundColor;
		if (bg.A == 0)
			return;

		var bounds = layoutBox.Bounds;
		sink.FillBackground(new(0, 0, bounds.Width, bounds.Height), bg);
    }

    private void RenderBorder(
		RenderProps renderProps,
		in LayoutBoxComponent layoutBox,
		IRenderCommandSink sink)
    {
		var border = renderProps.Border;
		if (border.Style == Tessera.Core.BoxModel.BorderStyle.None)
			return;

		var bounds = layoutBox.Bounds;
		sink.DrawBorder(new(0, 0, bounds.Width, bounds.Height), border);
    }

	private void RenderContent(
		RenderProps renderProps,
		Node node,
		in LayoutBoxComponent layoutBox,
		in RenderContext context,
		IRenderCommandSink sink)
    {
		if (node.TryGet<CanvasComponent>(out var canvas))
		{
			canvas.Painter?.Paint(
				new CanvasPaintContext(
					Node: node,
					LayoutBox: in layoutBox,
					RenderContext: in context,
					NodeContext: new Tessera.Core.Nodes.NodePropertyContext(node),
					RenderProps: renderProps),
				canvas.Commands);

			RenderCanvas(canvas, in layoutBox, sink);
			return;
		}

        if (!node.TryGet<TextContentComponent>(out var component))
			return;

		var text = component.Text;
		if (string.IsNullOrEmpty(text))
			return;

		// Only render text content by default for leaf layout nodes.
		if (!node.TryGet<LayoutNodeComponent>(out var layoutNode) || layoutNode.Layout is not LeafLayout)
			return;

		var clip = sink.Clip;
		if (clip.Width <= 0 || clip.Height <= 0)
			return;

		// Inset content by border thickness so text is not overwritten by the border.
		var bounds = layoutBox.Bounds;
		var insets = renderProps.Border.Resolve(bounds.Width, bounds.Height, context.UnitConverter);
		var contentX = insets.Left;
		var contentY = insets.Top;
		var contentWidth = Math.Max(0, clip.Width - insets.Left - insets.Right);
		var contentHeight = Math.Max(0, clip.Height - insets.Top - insets.Bottom);
		if (contentWidth <= 0 || contentHeight <= 0)
			return;

		var lines = TextWrap.WrapText(text, maxWidth: Math.Max(1, contentWidth));

		var x = clip.X + contentX;
		var y = clip.Y + contentY;
		var maxLines = Math.Min(lines.Count, contentHeight);
		for (var i = 0; i < maxLines; i++)
		{
			sink.Write(x, y + i, lines[i], renderProps.ForegroundColor, bg: null, renderProps.TextStyle);
		}
    }

	private static void RenderCanvas(CanvasComponent canvas, in LayoutBoxComponent layoutBox, IRenderCommandSink sink)
	{
		// If no content is visible, skip all work.
		var visibleClip = sink.Clip;
		if (visibleClip.Width <= 0 || visibleClip.Height <= 0)
			return;

		// Canvas coordinates are content-local (0,0 at the node's content top-left),
		// independent of the current viewport clip.
		var bounds = layoutBox.Bounds;
		var contentBounds = layoutBox.ContentBounds;
		var originX = contentBounds.X - bounds.X;
		var originY = contentBounds.Y - bounds.Y;
		var contentWidth = contentBounds.Width;
		var contentHeight = contentBounds.Height;
		if (contentWidth <= 0 || contentHeight <= 0)
			return;

		var commands = canvas.Commands.Commands;
		for (var i = 0; i < commands.Count; i++)
		{
			var cmd = commands[i];
			switch (cmd.Kind)
			{
				case CanvasCommandKind.Clear:
					sink.FillBackground(new(originX, originY, contentWidth, contentHeight), cmd.Fill);
					break;

				case CanvasCommandKind.FillBackground:
					sink.FillBackground(new(originX + cmd.Rect.X, originY + cmd.Rect.Y, cmd.Rect.Width, cmd.Rect.Height), cmd.Fill);
					break;

				case CanvasCommandKind.DrawBorder:
					sink.DrawBorder(new(originX + cmd.Rect.X, originY + cmd.Rect.Y, cmd.Rect.Width, cmd.Rect.Height), cmd.Border);
					break;

				case CanvasCommandKind.WriteText:
				{
					var x = originX + cmd.X;
					var y = originY + cmd.Y;

					if (cmd.Unbound)
						sink.WriteUnbound(x, y, cmd.Text ?? string.Empty, cmd.Foreground, cmd.Background, cmd.Style);
					else
						sink.Write(x, y, cmd.Text ?? string.Empty, cmd.Foreground, cmd.Background, cmd.Style);
					break;
				}

				default:
					throw new ArgumentOutOfRangeException(nameof(cmd.Kind), cmd.Kind, message: null);
			}
		}
	}
}

using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

internal sealed class RenderCommandSink : IRenderCommandSink
{
	private readonly List<RenderCommand> _commands = [];
	private readonly Rectangle _unboundClip;

	public Rectangle Clip { get; }

	public IReadOnlyList<RenderCommand> Commands => _commands;

	public RenderCommandSink(Rectangle clip, Rectangle unboundClip)
	{
		Clip = clip;
		_unboundClip = unboundClip;
	}

	public void FillBackground(Rectangle rect, RgbaColor bg)
	{
		_commands.Add(RenderCommand.FillBackground(rect, bg));
	}

	public void DrawBorder(Rectangle rect, Border border)
	{
		_commands.Add(RenderCommand.DrawBorder(rect, border));
	}

	public void Write(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None)
	{
		if (string.IsNullOrEmpty(text))
			return;

		_commands.Add(RenderCommand.WriteText(x, y, text, fg, bg, style, unbound: false));
	}

	public void WriteUnbound(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None)
	{
		if (string.IsNullOrEmpty(text))
			return;

		_commands.Add(RenderCommand.WriteText(x, y, text, fg, bg, style, unbound: true));
	}

	public Rectangle GetUnboundClip() => _unboundClip;
}

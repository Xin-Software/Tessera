using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

internal enum RenderCommandKind
{
	FillBackground,
	DrawBorder,
	WriteText,
}

internal readonly record struct RenderCommand(
	RenderCommandKind Kind,
	Rectangle Rect,
	Border Border,
	int X,
	int Y,
	string? Text,
	RgbaColor? Foreground,
	RgbaColor? Background,
	TextStyle Style,
	bool Unbound,
	RgbaColor Fill)
{
	public static RenderCommand FillBackground(Rectangle rect, RgbaColor bg)
		=> new(
			RenderCommandKind.FillBackground,
			rect,
			default,
			0,
			0,
			null,
			null,
			null,
			TextStyle.None,
			Unbound: false,
			Fill: bg);

	public static RenderCommand DrawBorder(Rectangle rect, Border border)
		=> new(
			RenderCommandKind.DrawBorder,
			rect,
			border,
			0,
			0,
			null,
			null,
			null,
			TextStyle.None,
			Unbound: false,
			Fill: default);

	public static RenderCommand WriteText(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style, bool unbound)
		=> new(
			RenderCommandKind.WriteText,
			default,
			default,
			x,
			y,
			text,
			fg,
			bg,
			style,
			Unbound: unbound,
			Fill: default);
}

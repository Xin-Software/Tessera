using System.Text;
using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

internal sealed class CellBufferRenderCommandSink : IRenderCommandSink
{
	private readonly CellBuffer _buffer;
	private readonly IUnitConverter _unitConverter;
	private readonly Rectangle _boundsClip;
	private readonly Rectangle _contentClip;
	private readonly Rectangle _viewport;

	public Rectangle Clip => _contentClip;

	public CellBufferRenderCommandSink(
		CellBuffer buffer,
		Rectangle boundsClip,
		Rectangle contentClip,
		Rectangle viewport,
		IUnitConverter unitConverter)
	{
		_buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
		_unitConverter = unitConverter ?? throw new ArgumentNullException(nameof(unitConverter));
		_boundsClip = boundsClip;
		_contentClip = contentClip;
		_viewport = viewport;
	}

	public void FillBackground(Rectangle rect, RgbaColor bg)
	{
		var clip = rect.GetIntersection(_boundsClip);
		if (clip.Width <= 0 || clip.Height <= 0)
			return;

		_buffer.FillBackground(clip.X, clip.Y, clip.Width, clip.Height, bg);
	}

	public void DrawBorder(Rectangle rect, Border border)
	{
		var clip = rect.GetIntersection(_boundsClip);
		if (clip.Width <= 0 || clip.Height <= 0)
			return;

		DrawBorderClipped(_buffer, border, _unitConverter, rect, _boundsClip, _viewport);
	}

	public void Write(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None)
		=> WriteClipped(x, y, text, fg, bg, style, _contentClip);

	public void WriteUnbound(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None)
		=> WriteClipped(x, y, text, fg, bg, style, _boundsClip);

	private void WriteClipped(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style, Rectangle clip)
	{
		if (string.IsNullOrEmpty(text))
			return;

		// Quick reject on y
		if (y < clip.Y || y >= clip.Bottom)
			return;

		if (x >= clip.Right)
			return;

		var offset = 0;
		foreach (var rune in text.EnumerateRunes())
		{
			var v = rune.Value;

			// Failsafe: don't allow line-breaking/control characters to enter the buffer via Write().
			if (v is '\n' or '\r' or 0x0085 or 0x2028 or 0x2029)
				break;

			// Replace ASCII/C1 control characters (incl ESC) with a space.
			var safeRune = (v < 0x20) || (v == 0x7F) || (v >= 0x80 && v < 0xA0)
				? new Rune(' ')
				: rune;

			var dx = x + offset;
			offset++;

			if (dx < clip.X)
				continue;
			if (dx >= clip.Right)
				break;
			if (dx < 0 || dx >= _buffer.Width || y < 0 || y >= _buffer.Height)
				continue;

			// Null fg/bg means "don't change" (compose over what's already there).
			// This preserves the prior behavior where background fills and text were rendered to separate layers.
			var existing = _buffer[dx, y];
			_buffer[dx, y] = new Cell(
				safeRune,
				fg ?? existing.Foreground,
				bg ?? existing.Background,
				style);
		}
	}

	private static void DrawBorderClipped(CellBuffer buffer, Border border, IUnitConverter unitConverter, Rectangle rect, Rectangle clip, Rectangle viewport)
	{
		var insets = border.Resolve(viewport.Width, viewport.Height, unitConverter);
		var visualThickness = border.GetVisualThickness(viewport.Width, viewport.Height, unitConverter);
		var color = border.Color;

		var hasTop = insets.Top > 0;
		var hasRight = insets.Right > 0;
		var hasBottom = insets.Bottom > 0;
		var hasLeft = insets.Left > 0;

		if (!hasTop && !hasRight && !hasBottom && !hasLeft)
			return;

		var thicknessSum = 0;
		var thicknessCount = 0;
		if (hasTop) { thicknessSum += visualThickness.Top; thicknessCount++; }
		if (hasRight) { thicknessSum += visualThickness.Right; thicknessCount++; }
		if (hasBottom) { thicknessSum += visualThickness.Bottom; thicknessCount++; }
		if (hasLeft) { thicknessSum += visualThickness.Left; thicknessCount++; }
		var avgThickness = thicknessCount == 0 ? 0.0 : (double)thicknessSum / thicknessCount;

		var (topChar, bottomChar, leftChar, rightChar, topLeft, topRight, bottomLeft, bottomRight) = border.Style switch
		{
			BorderStyle.Solid => GetSolidBorderChars(avgThickness),
			BorderStyle.Dashed => GetDashedBorderChars(avgThickness),
			BorderStyle.Dotted => ('·', '·', '·', '·', '·', '·', '·', '·'),
			BorderStyle.Double => ('═', '═', '║', '║', '╔', '╗', '╚', '╝'),
			_ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ')
		};

		var x = rect.X;
		var y = rect.Y;
		var width = rect.Width;
		var height = rect.Height;
		if (width <= 0 || height <= 0)
			return;

		if (hasTop)
		{
			var topY = y;
			for (var col = 1; col < width - 1; col++)
			{
				var px = x + col;
				if (!clip.Contains(px, topY)) continue;
				if (px < 0 || px >= buffer.Width || topY < 0 || topY >= buffer.Height) continue;
				var existing = buffer[px, topY];
				buffer[px, topY] = new Cell(new Rune(topChar), color, existing.Background, TextStyle.None);
			}
		}

		if (hasBottom)
		{
			var bottomY = y + height - 1;
			for (var col = 1; col < width - 1; col++)
			{
				var px = x + col;
				if (!clip.Contains(px, bottomY)) continue;
				if (px < 0 || px >= buffer.Width || bottomY < 0 || bottomY >= buffer.Height) continue;
				var existing = buffer[px, bottomY];
				buffer[px, bottomY] = new Cell(new Rune(bottomChar), color, existing.Background, TextStyle.None);
			}
		}

		if (hasLeft)
		{
			var leftX = x;
			for (var row = 1; row < height - 1; row++)
			{
				var py = y + row;
				if (!clip.Contains(leftX, py)) continue;
				if (leftX < 0 || leftX >= buffer.Width || py < 0 || py >= buffer.Height) continue;
				var existing = buffer[leftX, py];
				buffer[leftX, py] = new Cell(new Rune(leftChar), color, existing.Background, TextStyle.None);
			}
		}

		if (hasRight)
		{
			var rightX = x + width - 1;
			for (var row = 1; row < height - 1; row++)
			{
				var py = y + row;
				if (!clip.Contains(rightX, py)) continue;
				if (rightX < 0 || rightX >= buffer.Width || py < 0 || py >= buffer.Height) continue;
				var existing = buffer[rightX, py];
				buffer[rightX, py] = new Cell(new Rune(rightChar), color, existing.Background, TextStyle.None);
			}
		}

		void SetCorner(int cx, int cy, char c)
		{
			if (!clip.Contains(cx, cy)) return;
			if (cx < 0 || cx >= buffer.Width || cy < 0 || cy >= buffer.Height) return;
			var existing = buffer[cx, cy];
			buffer[cx, cy] = new Cell(new Rune(c), color, existing.Background, TextStyle.None);
		}

		var topYCorner = y;
		var bottomYCorner = y + height - 1;
		var leftXCorner = x;
		var rightXCorner = x + width - 1;

		if (hasTop || hasLeft)
		{
			var c = (hasTop && hasLeft) ? topLeft : (hasTop ? topChar : leftChar);
			SetCorner(leftXCorner, topYCorner, c);
		}

		if (hasTop || hasRight)
		{
			var c = (hasTop && hasRight) ? topRight : (hasTop ? topChar : rightChar);
			SetCorner(rightXCorner, topYCorner, c);
		}

		if (hasBottom || hasLeft)
		{
			var c = (hasBottom && hasLeft) ? bottomLeft : (hasBottom ? bottomChar : leftChar);
			SetCorner(leftXCorner, bottomYCorner, c);
		}

		if (hasBottom || hasRight)
		{
			var c = (hasBottom && hasRight) ? bottomRight : (hasBottom ? bottomChar : rightChar);
			SetCorner(rightXCorner, bottomYCorner, c);
		}
	}

	private static (char top, char bottom, char left, char right, char topLeft, char topRight, char bottomLeft, char bottomRight) GetSolidBorderChars(double thickness)
		=> thickness switch
		{
			>= 8.0 => ('█', '█', '█', '█', '█', '█', '█', '█'),
			>= 4.0 => ('▀', '▄', '▌', '▐', '▛', '▜', '▙', '▟'),
			>= 2.0 => ('━', '━', '┃', '┃', '┏', '┓', '┗', '┛'),
			>= 1.0 => ('─', '─', '│', '│', '┌', '┐', '└', '┘'),
			_ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ')
		};

	private static (char top, char bottom, char left, char right, char topLeft, char topRight, char bottomLeft, char bottomRight) GetDashedBorderChars(double thickness)
		=> thickness switch
		{
			>= 4.0 => ('▘', '▗', '▘', '▗', '▘', '▚', '▚', '▗'),
			>= 2.0 => ('╍', '╍', '╏', '╏', '┏', '┓', '┗', '┛'),
			>= 1.0 => ('╌', '╌', '╎', '╎', '┌', '┐', '└', '┘'),
			_ => (' ', ' ', ' ', ' ', ' ', ' ', ' ', ' '),
		};
}

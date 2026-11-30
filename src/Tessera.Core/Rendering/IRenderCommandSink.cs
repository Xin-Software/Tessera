using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

/// <summary>
/// Restricted drawing surface for renderers.
/// The sink enforces clipping and limits the operations a renderer can perform.
/// </summary>
public interface IRenderCommandSink
{
	Rectangle Clip { get; }

	void FillBackground(Rectangle rect, RgbaColor bg);

	void DrawBorder(Rectangle rect, Border border);

	void Write(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None);

	void WriteUnbound(int x, int y, string text, RgbaColor? fg, RgbaColor? bg, TextStyle style = TextStyle.None);
}

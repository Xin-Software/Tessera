using Tessera.Core.Layout;
using Tessera.Core.Nodes;

namespace Tessera.Core.Rendering;

public interface INodeRenderer
{
	void Render(
		in RenderContext context,
		Node node,
		in LayoutBoxComponent layoutBox,
		IRenderCommandSink sink);
}

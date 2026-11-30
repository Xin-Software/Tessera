namespace Tessera.Core.Rendering;

public readonly record struct NodeRenderComponent(INodeRenderer Renderer)
{
	public static NodeRenderComponent Default { get; } = new(DefaultNodeRenderer.Instance);
}

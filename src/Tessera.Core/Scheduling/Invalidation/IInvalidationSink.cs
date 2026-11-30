using Tessera.Core.Nodes;

namespace Tessera.Core.Scheduling.Invalidation;

/// <summary>
/// Narrow surface for requesting invalidation from application code.
/// This intentionally does not expose draining/inspection.
/// </summary>
public interface IInvalidationSink
{
	void InvalidateLayout(Node node);
	void InvalidateRender(Node node);
	void InvalidatePresent(Node node);
	void InvalidateAll();
}

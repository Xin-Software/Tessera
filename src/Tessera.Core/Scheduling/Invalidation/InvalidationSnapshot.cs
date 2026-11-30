using Tessera.Core.Geometry;
using Tessera.Core.Nodes;

namespace Tessera.Core.Scheduling.Invalidation;

public sealed record InvalidationSnapshot(
	DirtyFlags Effects,
	IReadOnlySet<Node> LayoutRoots,
	IReadOnlySet<Node> RenderRoots,
	Optional<Rectangle> DirtyRegion);

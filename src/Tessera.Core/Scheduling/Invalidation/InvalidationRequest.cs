using Tessera.Core.Nodes;

namespace Tessera.Core.Scheduling.Invalidation;

public readonly record struct InvalidationRequest(
	InvalidationKind Kind,
	Node Node);

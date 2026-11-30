using Tessera.Core.Diagnostics;
using Tessera.Core.Geometry;
using Tessera.Core.Nodes;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;

namespace Tessera.Core.Scheduling.Pipeline;

public readonly record struct UpdateContext(
	Node Root,
	Rectangle Viewport,
	FrameTime Time,
	IInvalidationSink Invalidation,
	IDiagnosticSink? Diagnostics);

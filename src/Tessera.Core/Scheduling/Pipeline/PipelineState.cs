using Tessera.Core.Diagnostics;
using Tessera.Core.Geometry;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Surface;

namespace Tessera.Core.Scheduling.Pipeline;

public sealed class PipelineState
{
	public Node Root { get; }
	public RenderScene Scene { get; }

	public CellBuffer? Buffer { get; set; }
	public Rectangle Viewport { get; set; }
	public Optional<Rectangle> Clip { get; set; } = Optional<Rectangle>.Unset;

	public bool ForceFull { get; set; }
	public bool WantsContinuous { get; set; }
	public bool StopRequested { get; set; }

	public IDiagnosticSink? Diagnostics { get; }

	public PipelineState(Node root, RenderScene scene, IDiagnosticSink? diagnostics)
	{
		if (root.IsNone)
			throw new ArgumentException("Root cannot be None.", nameof(root));

		Root = root;
		Scene = scene ?? throw new ArgumentNullException(nameof(scene));
		Diagnostics = diagnostics;
		Viewport = Rectangle.Empty;
	}
}

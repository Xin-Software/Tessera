namespace Tessera.Core.Rendering.Canvas;

/// <summary>
/// Attaching this component to a node enables immediate "canvas" style drawing.
///
/// If <see cref="Painter"/> is provided, it is invoked during rendering with a
/// <see cref="CanvasPaintContext"/> (including a <see cref="Tessera.Core.Nodes.NodePropertyContext"/>)
/// so consumers can draw based on node context and resolved properties.
///
/// Commands are recorded into <see cref="Commands"/> and then rendered by the default renderer.
/// </summary>
public sealed class CanvasComponent
{
    public CanvasCommandList Commands { get; }

    public ICanvasPainter? Painter { get; }

    public CanvasComponent(CanvasCommandList commands, ICanvasPainter? painter = null)
    {
        Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        Painter = painter;
    }
}

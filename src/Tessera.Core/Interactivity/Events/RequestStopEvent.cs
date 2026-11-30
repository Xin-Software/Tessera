namespace Tessera.Core.Interactivity.Events;

/// <summary>
/// A driver-originated request to stop the outer frame loop.
/// Typically handled by a root handler or by the frame pipeline directly.
/// </summary>
public readonly record struct RequestStopEvent(
    InputEventTarget Target = InputEventTarget.Root,
    bool Bubble = false
) : IInputEvent;

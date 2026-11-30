namespace Tessera.Core.Interactivity.Events;

public enum MouseInputKind
{
    Move,
    Down,
    Up,
    Wheel
}

[Flags]
public enum MouseButtons
{
    None = 0,
    Left = 1,
    Right = 2,
    Middle = 4
}

/// <summary>
/// Mouse input event.
/// Drivers can map their native mouse reporting into this shape.
/// </summary>
public readonly record struct MouseInputEvent(
    MouseInputKind Kind,
    int X,
    int Y,
    MouseButtons Buttons = MouseButtons.None,
    int WheelDelta = 0,
    ConsoleModifiers Modifiers = 0,
    InputEventTarget Target = InputEventTarget.KeyFocus,
    bool Bubble = true
) : IInputEvent;

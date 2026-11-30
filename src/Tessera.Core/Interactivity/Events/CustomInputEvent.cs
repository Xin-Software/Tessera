namespace Tessera.Core.Interactivity.Events;

/// <summary>
/// A consumer-defined input event for future extensibility.
/// Note: If <see cref="Payload"/> is a value type, it will be boxed.
/// </summary>
public readonly record struct CustomInputEvent(
    object? Payload,
    InputEventTarget Target = InputEventTarget.WithHandler,
    bool Bubble = true
) : IInputEvent;

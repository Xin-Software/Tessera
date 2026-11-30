namespace Tessera.Core.Interactivity.Events;

public readonly record struct ResizeEvent(
    int Width,
    int Height
) : IInputEvent
{
    public InputEventTarget Target => InputEventTarget.Root;
    public bool Bubble => false;
}
namespace Tessera.Core.Interactivity.Events;

public readonly record struct KeyPressEvent(
    ConsoleKey Key,
    char Char,
    ConsoleModifiers Modifiers,
    bool Bubble = true
) : IInputEvent
{
    public InputEventTarget Target => InputEventTarget.KeyFocus;
}
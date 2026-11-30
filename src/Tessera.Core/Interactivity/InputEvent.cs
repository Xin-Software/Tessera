namespace Tessera.Core.Interactivity;

public enum InputEventTarget
{
    Root,
    KeyFocus,
    WithHandler
}

public interface IInputEvent
{
    InputEventTarget Target { get; }
    bool Bubble { get; }
}


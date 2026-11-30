namespace Tessera.Core.Interactivity;

public readonly record struct EventResult(
    bool StopPropagation
)
{
    public static EventResult Continue => new(false);
    public static EventResult Stop => new(true);
}
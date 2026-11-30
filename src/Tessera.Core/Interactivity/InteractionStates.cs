namespace Tessera.Core.Interactivity;

/// <summary>
/// Common interaction states that can be attached to nodes and consumed by property rules.
/// </summary>
public readonly record struct HoverState(bool IsHovering);

/// <summary>
/// Focus state for nodes that can receive input focus.
/// </summary>
public readonly record struct FocusState(bool IsFocused);

/// <summary>
/// Active/pressed state for click or press interactions.
/// </summary>
public readonly record struct ActiveState(bool IsActive);

/// <summary>
/// Disabled state to suppress interaction and styling rules.
/// </summary>
public readonly record struct DisabledState(bool IsDisabled);

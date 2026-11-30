namespace Tessera.Core.Rendering;

/// <summary>
/// Per-node Z ordering within a <see cref="RenderTree"/>.
/// Higher values are rendered above lower values.
/// </summary>
public readonly record struct ZIndexComponent(int Value);

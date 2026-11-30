using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering;

/// <summary>
/// Simple text content for leaf nodes.
/// </summary>
public readonly record struct TextContentComponent(
    string Text
);

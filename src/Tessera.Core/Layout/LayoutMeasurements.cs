using Tessera.Core.Geometry;
using Tessera.Core.Nodes;
using Tessera.Core.Values;

namespace Tessera.Core.Layout;

/// <summary>Reusable measurements from one arrangement pass.</summary>
internal sealed class LayoutMeasurements(IUnitConverter unitConverter) : IUnitConverter
{
    private Dictionary<Key, (Size Size, long Version)>? _sizes;

    public IUnitConverter UnitConverter { get; } = unitConverter;

    public long CallbackVersion { get; private set; }

    public readonly record struct Key(Node Node, ILayoutDefinition Layout, Size AvailableSize, bool AllowVerticalOverflow);

    public bool TryGet(Key key, out Size size)
    {
        if (_sizes is not null && _sizes.TryGetValue(key, out var entry) && entry.Version == CallbackVersion)
        {
            size = entry.Size;
            return true;
        }

        size = default;
        return false;
    }

    public void Store(Key key, Size size)
        => (_sizes ??= new())[key] = (size, CallbackVersion);

    public void BeforeCallback()
    {
        // Extensible code can observe or mutate any node in the graph.
        CallbackVersion++;
    }

    int IUnitConverter.ConvertToCells(double value, string fromUnit, bool isVertical)
    {
        BeforeCallback();
        return UnitConverter.ConvertToCells(value, fromUnit, isVertical);
    }
}

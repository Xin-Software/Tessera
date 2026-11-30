namespace Tessera.Core.Values;

public readonly record struct RgbaColor(
    byte R,
    byte G,
    byte B,
    byte A = 255
)
{
    public static RgbaColor Transparent { get; } = new(0, 0, 0, 0);
}
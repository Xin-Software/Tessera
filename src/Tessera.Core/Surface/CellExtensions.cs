using System.Text;

namespace Tessera.Core.Surface;

public static class CellExtensions
{
    public static bool IsTransparent(this Cell cell)
    {
        return IsTransparentColor(cell.Background);
    }

    internal static bool IsTransparentColor(Values.RgbaColor? color)
        => color is null or { A: 0 };
}

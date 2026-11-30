namespace Tessera.Core.Text;

[System.Flags]
public enum TextStyle
{
    None = 0,
    Bold = 1 << 0,
    Italic = 1 << 1,
    Underline = 1 << 2,
    Inverse = 1 << 3
}
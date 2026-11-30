namespace Tessera.Core.BoxModel;

using Tessera.Core.Values;

/// <summary>
/// Represents margin values for an element (in cells).
/// Margin does not draw anything; it affects layout spacing around the element.
/// </summary>
public readonly record struct Margin
{
    public LengthValue Top { get; }
    public LengthValue Right { get; }
    public LengthValue Bottom { get; }
    public LengthValue Left { get; }

    private Margin(
        LengthValue top, 
        LengthValue right, 
        LengthValue bottom, 
        LengthValue left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    public static Margin FromSides(
        LengthValue top, 
        LengthValue right, 
        LengthValue bottom, 
        LengthValue left)
        => new(top, right, bottom, left);

    public static Margin None => new(
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0), 
        LengthValue.FromCells(0));

    public static Margin Uniform(LengthValue value)
        => new(value, value, value, value);

    public BoxInsets Resolve(int availableWidth, int availableHeight, IUnitConverter unitConverter)
    {
        var top = Top.Resolve(availableHeight, true, unitConverter);
        var bottom = Bottom.Resolve(availableHeight, true, unitConverter);
        var left = Left.Resolve(availableWidth, false, unitConverter);
        var right = Right.Resolve(availableWidth, false, unitConverter);

        return new BoxInsets(top, right, bottom, left);
    }
}

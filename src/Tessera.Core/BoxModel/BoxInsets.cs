namespace Tessera.Core.BoxModel;

/// <summary>
/// Represents the box model insets (padding, borders, etc.) for an element.
/// These insets reduce the available space for content.
/// </summary>
public readonly struct BoxInsets
{
    public int Top { get; }
    public int Right { get; }
    public int Bottom { get; }
    public int Left { get; }

    public BoxInsets(int top, int right, int bottom, int left)
    {
        Top = Math.Max(0, top);
        Right = Math.Max(0, right);
        Bottom = Math.Max(0, bottom);
        Left = Math.Max(0, left);
    }

    public static BoxInsets Zero => new(0, 0, 0, 0);

    /// <summary>
    /// Combines two BoxInsets (e.g., padding + border).
    /// </summary>
    public static BoxInsets Combine(BoxInsets a, BoxInsets b)
    {
        return new BoxInsets(
            a.Top + b.Top,
            a.Right + b.Right,
            a.Bottom + b.Bottom,
            a.Left + b.Left
        );
    }

    /// <summary>
    /// Total horizontal insets (left + right)
    /// </summary>
    public int HorizontalTotal => Left + Right;

    /// <summary>
    /// Total vertical insets (top + bottom)
    /// </summary>
    public int VerticalTotal => Top + Bottom;

    /// <summary>
    /// The offset position where content should be placed within the element's buffer.
    /// </summary>
    public (int X, int Y) ContentOffset => (Left, Top);

    /// <summary>
    /// Calculates the content size given an available size, accounting for insets.
    /// Ensures content size is never negative.
    /// </summary>
    public (int Width, int Height) GetContentSize(int availableWidth, int availableHeight)
    {
        var contentWidth = Math.Max(0, availableWidth - HorizontalTotal);
        var contentHeight = Math.Max(0, availableHeight - VerticalTotal);
        return (contentWidth, contentHeight);
    }

    /// <summary>
    /// Calculates the outer size needed given a desired content size.
    /// </summary>
    public (int Width, int Height) GetOuterSize(int contentWidth, int contentHeight)
    {
        return (contentWidth + HorizontalTotal, contentHeight + VerticalTotal);
    }

    /// <summary>
    /// Clamps the insets so that content area has at least the specified minimum dimensions.
    /// </summary>
    public BoxInsets Clamp(int availableWidth, int availableHeight, int minContentWidth = 0, int minContentHeight = 0)
    {
        var maxHorizontal = Math.Max(0, availableWidth - minContentWidth);
        var maxVertical = Math.Max(0, availableHeight - minContentHeight);

        var scale = 1.0;

        if (HorizontalTotal > maxHorizontal && HorizontalTotal > 0)
        {
            scale = Math.Min(scale, (double)maxHorizontal / HorizontalTotal);
        }

        if (VerticalTotal > maxVertical && VerticalTotal > 0)
        {
            scale = Math.Min(scale, (double)maxVertical / VerticalTotal);
        }

        if (scale >= 1.0)
        {
            return this;
        }

        return new BoxInsets(
            (int)(Top * scale),
            (int)(Right * scale),
            (int)(Bottom * scale),
            (int)(Left * scale)
        );
    }
}

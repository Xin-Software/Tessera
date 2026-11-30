using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Css.Models;

namespace Tessera.Css;

public sealed record CssStyle
{
    public string? Display { get; init; }

    /// <summary>
    /// How this element participates in its parent's formatting context (inline-level vs block-level).
    /// </summary>
    public DisplayOutside DisplayOutside { get; init; } = DisplayOutside.Inline;

    /// <summary>
    /// How this element lays out its children (flow/flex/grid).
    /// </summary>
    public DisplayInside DisplayInside { get; init; } = DisplayInside.Flow;

    public FlexWrap FlexWrap { get; init; } = FlexWrap.NoWrap;

    public LengthValue Width { get; init; } = LengthValue.Auto;

    public IReadOnlyList<GridTemplateColumns.GridTrack>? GridTemplateColumns { get; init; }

    public IReadOnlyList<GridTemplateRows.GridTrack>? GridTemplateRows { get; init; }
    
    public GridGap? GridGap { get; init; }
    
    public Padding? Padding { get; init; }
    
    public Border? Border { get; init; }

    public Margin? Margin { get; init; }
    
    public RgbaColor? BackgroundColor { get; init; }
    public RgbaColor? ForegroundColor { get; init; }
    public TextStyle TextStyle { get; init; } = TextStyle.None;

    public CssWhiteSpace WhiteSpace { get; init; } = CssWhiteSpace.Normal;

    // Alignment (subset)
    public CssTextAlign TextAlign { get; init; } = CssTextAlign.Left;
    public CssVerticalAlign VerticalAlign { get; init; } = CssVerticalAlign.Baseline;

    // Flex alignment (row direction only for now)
    public CssJustifyContent JustifyContent { get; init; } = CssJustifyContent.FlexStart;
    public CssAlignItems AlignItems { get; init; } = CssAlignItems.Stretch;
    public CssAlignSelf AlignSelf { get; init; } = CssAlignSelf.Auto;

    // Grid alignment
    public CssAlignItems JustifyItems { get; init; } = CssAlignItems.Stretch;
    public CssAlignItems GridAlignItems { get; init; } = CssAlignItems.Stretch;
    public CssAlignSelf JustifySelf { get; init; } = CssAlignSelf.Auto;
    public CssAlignSelf GridAlignSelf { get; init; } = CssAlignSelf.Auto;

    public static CssStyle Default { get; } = new();

    public bool IsInlineLevel => DisplayOutside == DisplayOutside.Inline;
    public bool IsBlockLevel => DisplayOutside == DisplayOutside.Block;
}

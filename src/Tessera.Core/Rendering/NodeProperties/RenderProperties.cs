using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Core.Rendering.NodeProperties;

public sealed record RenderProps(
    Border Border,
    RgbaColor BackgroundColor,
    RgbaColor ForegroundColor,
    TextStyle TextStyle
) : IPropertySetType<RenderProps, RenderPropsPatch>
{
    public static RenderProps Default => new(
        Border: Border.None,
        BackgroundColor: new RgbaColor(0, 0, 0, 0),
        ForegroundColor: new RgbaColor(255, 255, 255),
        TextStyle: TextStyle.None
    );

    public RenderProps ApplyPatch(RenderPropsPatch patch)
        => new(
            Border: patch.Border.GetValueOr(Border),
            BackgroundColor: patch.BackgroundColor.GetValueOr(BackgroundColor),
            ForegroundColor: patch.ForegroundColor.GetValueOr(ForegroundColor),
            TextStyle: patch.TextStyle.GetValueOr(TextStyle)
        );
}

public sealed record RenderPropsPatch(
    Optional<Border> Border = default,
    Optional<RgbaColor> BackgroundColor = default,
    Optional<RgbaColor> ForegroundColor = default,
    Optional<TextStyle> TextStyle = default
) : IPropertyPatch<RenderProps, RenderPropsPatch>
{
    public static RenderPropsPatch None => new();

    public RenderPropsPatch Merge(RenderPropsPatch other)
        => new(
            Border: other.Border.HasValue ? other.Border : Border,
            BackgroundColor: other.BackgroundColor.HasValue ? other.BackgroundColor : BackgroundColor,
            ForegroundColor: other.ForegroundColor.HasValue ? other.ForegroundColor : ForegroundColor,
            TextStyle: other.TextStyle.HasValue ? other.TextStyle : TextStyle
        );

    public RenderProps ApplyTo(RenderProps baseline)
        => baseline.ApplyPatch(this);
}
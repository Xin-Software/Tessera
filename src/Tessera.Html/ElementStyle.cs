using AngleSharp.Css.Dom;
using Tessera.Core.BoxModel;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Css;
using Tessera.Css.Models;
using Tessera.Css.Parsing;

namespace Tessera.Html;

internal sealed record ElementStyle(string Display, ILayoutDefinition Layout, LayoutProps Box, RenderProps Paint,
    Ink Ink, string TextAlign, bool Preformatted, LengthValue Width, LengthValue Height, bool BorderBox)
{
    private static readonly LayoutProps DefaultBox = LayoutProps.Default;
    private static readonly LinearLayout ColumnLayout = LinearLayout.Simple(Axis.Column);

    public string Float { get; init; } = "";
    public string Clear { get; init; } = "";
    public FixedPosition? Fixed { get; init; }
    public bool AtomicInline => Display is "inline-block" or "inline-flex" or "inline-grid" or "inline-table";
    public bool Hidden => Display == "none";
    public bool Inline => IsInline(Display);
    public bool SeparateItems => Display is "flex" or "inline-flex" or "grid" or "inline-grid";

    public static ElementStyle Read(ICssStyleDeclaration css, Ink parent, bool forceBox)
    {
        string Get(string name) => css.GetPropertyValue(name);
        LengthValue Length(string name) => CssWidthParser.TryParse(Get(name), out var value) && !value.IsAuto
            ? value : LengthValue.None;
        RgbaColor? Color(string name) => CssColorParser.TryParse(Get(name), Get, out var color) ? color : null;

        var display = Get("display");
        var floatSide = Get("float");
        var fixedPosition = FixedPosition.Read(css);
        var foreground = Color("color") ?? parent.Foreground;
        var background = Color("background-color");
        var style = TextStyle.None;
        if (Get("font-weight") is "bold" or "bolder" || int.TryParse(Get("font-weight"), out int weight) && weight >= 600)
            style |= TextStyle.Bold;
        if (Get("font-style") is "italic" or "oblique")
            style |= TextStyle.Italic;
        if (Get("text-decoration-line").Contains("underline") || parent.Style.HasFlag(TextStyle.Underline))
            style |= TextStyle.Underline;

        var ink = new Ink(foreground, background is { A: > 0 } ? background : parent.Background, style);
        bool preformatted = Get("white-space") is "pre" or "pre-wrap";
        if (!forceBox && IsInline(display) && floatSide is not ("left" or "right") && fixedPosition is null)
            return new(display, ColumnLayout, DefaultBox,
                new(Border.None, background ?? RgbaColor.Transparent, foreground, style),
                ink, "", preformatted, LengthValue.Auto, LengthValue.Auto, false);

        var padding = Padding.FromSides(Length("padding-top"), Length("padding-right"), Length("padding-bottom"), Length("padding-left"));
        var margin = Margin.FromSides(Length("margin-top"), Length("margin-right"), Length("margin-bottom"), Length("margin-left"));

        var borderStyle = BorderStyle.None;
        RgbaColor? borderColor = null;
        LengthValue BorderSide(string side)
        {
            var line = CssBorderParser.TryParseStyle(Get($"border-{side}-style"));
            if (line is null or BorderStyle.None) return LengthValue.None;
            if (borderStyle == BorderStyle.None)
            {
                borderStyle = line.Value;
                borderColor = Color($"border-{side}-color") ?? foreground;
            }
            var width = Get($"border-{side}-width");
            // Any visible CSS stroke needs at least one terminal cell.
            return CssWidthParser.TryParse(width, out var value) && !value.IsAuto && value.Value == 0
                ? LengthValue.None : LengthValue.FromCells(1);
        }
        var border = Border.FromSides(BorderSide("top"), BorderSide("right"), BorderSide("bottom"), BorderSide("left"), borderStyle, borderColor);
        GridGap ReadGap()
        {
            var rowGap = Length("row-gap");
            // AngleSharp expands a single gap into a row value and an empty column declaration.
            var columnGap = css.Any(p => p.Name == "column-gap" && p.Value.Length == 0)
                ? rowGap : Length("column-gap");
            return new GridGap(rowGap, columnGap);
        }
        var layout = display switch
        {
            "grid" or "inline-grid" => (ILayoutDefinition)new GridLayout(
                Tracks(Get("grid-template-columns")), Tracks(Get("grid-template-rows"))) { Gap = ReadGap() },
            "flex" or "inline-flex" => new LinearLayout(
                Get("flex-direction") == "column" ? Axis.Column : Axis.Row,
                Get("flex-wrap") == "wrap" ? Wrap.Wrap : Wrap.None,
                Get("align-items") switch
                {
                    "start" or "flex-start" => Alignment.Start,
                    "end" or "flex-end" => Alignment.End,
                    "center" => Alignment.Center,
                    _ => Alignment.Stretch
                },
                Get("justify-content") switch
                {
                    "end" or "flex-end" => Distribution.End,
                    "center" => Distribution.Center,
                    "space-between" => Distribution.SpaceBetween,
                    "space-around" => Distribution.SpaceAround,
                    "space-evenly" => Distribution.SpaceEvenly,
                    _ => Distribution.Start
                }) { Gap = ReadGap() },
            _ => ColumnLayout
        };
        CssWidthParser.TryParse(Get("width"), out var width);
        CssWidthParser.TryParse(Get("height"), out var height);
        return new(display, layout, new(margin, border, padding),
            new(border, background ?? RgbaColor.Transparent, foreground, style),
            ink, Get("text-align"), preformatted, width, height, Get("box-sizing") == "border-box")
            { Float = floatSide, Clear = Get("clear"), Fixed = fixedPosition };
    }

    private static bool IsInline(string display) => display is "" or "inline" or "contents";

    private static GridAxisTemplate Tracks(string text)
    {
        if (!CssGridTemplateColumnParser.TryParse(text, out var tracks))
            return default;

        static GridTrackSize Size(GridTemplateColumns.GridTrack track) => track switch
        {
            GridTemplateColumns.FixedTrack f => GridTrackSize.Length(LengthValue.FromCells(f.Cells)),
            GridTemplateColumns.LengthTrack l => GridTrackSize.Length(l.Length),
            GridTemplateColumns.FractionTrack f when f.Fraction > 0 => GridTrackSize.Fraction(f.Fraction),
            _ => GridTrackSize.Auto()
        };

        var definitions = new List<GridTrackDefinition>();
        int remaining = 1000;
        foreach (var track in tracks)
        {
            if (remaining == 0) break;
            if (track is GridTemplateColumns.RepeatTrack repeat)
            {
                var pattern = repeat.Pattern.Take(remaining).Select(Size).ToArray();
                var count = Math.Min(remaining / pattern.Length, repeat.Count);
                definitions.Add(GridTrackDefinition.Repeat(count, pattern));
                remaining -= count * pattern.Length;
            }
            else
            {
                definitions.Add(GridTrackDefinition.Single(Size(track)));
                remaining--;
            }
        }
        return GridAxisTemplate.FromDefinitions(definitions);
    }
}

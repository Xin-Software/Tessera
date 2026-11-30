using Node = Tessera.Core.Nodes.Node;
using Tessera.Core.BoxModel;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using System.Text;
using Tessera.Core.Layout;
using Tessera.Core.Geometry;
using Tessera.Core.Values;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Css.Parsing;
using Tessera.Css;
using Tessera.Core.Text;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Rendering.NodeProperties;

namespace Tessera.Html;

internal sealed class HtmlTreeBuilder(RenderTree tree, IStyleCollection styles, CancellationToken cancellationToken, IElement? reveal, DocumentImages images, ColorAnimations animations, IReadOnlyList<ModalDialog> modals, ElementStyleCache? elementStyles)
{
    private readonly record struct StyledElement(ElementStyle Style, ICssStyleDeclaration Declarations);

    private readonly List<FixedBox> _fixed = [];
    private IElement? _canvasBackgroundSource;
    private Node? _targetNode;
    private InlineParagraph? _targetParagraph;
    private int _targetGlyph;

    public int? TargetRow()
    {
        if (_targetNode is not { } target || !target.TryGet<LayoutBoxComponent>(out var box)) return null;
        return box.ContentBounds.Y + (_targetParagraph?.LineAt(_targetGlyph, box.ContentBounds.Width) ?? 0);
    }

    public void AppendDocument(IElement? html)
    {
        if (html is null) return;
        var defaults = new Ink(RenderProps.Default.ForegroundColor, null, TextStyle.None);
        var root = ReadStyle(html, defaults);
        var style = root.Style;
        if (style.Hidden) return;
        var background = style.Paint.BackgroundColor;
        _canvasBackgroundSource = html;
        if (background.A == 0 && html.Owner?.Body is { } body)
        {
            var bodyStyle = ReadStyle(body, style.Ink, body.ParentElement == html ? root.Declarations : null).Style;
            if (!bodyStyle.Hidden)
            {
                background = bodyStyle.Paint.BackgroundColor;
                _canvasBackgroundSource = body;
            }
        }
        tree.Root.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(BackgroundColor: background)));
        tree.Root.AddChild(BuildBox(html, root, _fixed));
    }

    public (Node Node, SizedBox Size)? AppendDialog(IHtmlDialogElement dialog)
    {
        var styled = ReadStyle(dialog, new Ink(RenderProps.Default.ForegroundColor, null, TextStyle.None));
        if (styled.Style.Hidden || dialog.HasAttribute("hidden")) return null;
        var overlay = BuildOverlay(dialog, styled, _fixed);
        tree.Root.AddChild(overlay.Node);
        return overlay;
    }

    private (Node Node, SizedBox Size) BuildOverlay(IElement element, StyledElement styled, List<FixedBox> fixedBoxes)
    {
        var style = styled.Style;
        var background = style.Paint.BackgroundColor;
        style = style with
        {
            Box = style.Box with { Margin = Margin.None },
            Ink = style.Ink with { Background = background.A == 0 ? null : background }
        };
        var node = BuildContent(element, styled with { Style = style }, fixedBoxes, null, out var size);
        return (node, size ?? new SizedBox(LengthValue.Auto, LengthValue.Auto, Padding.None, Border.None));
    }

    public void ArrangeFixed(Size viewport, LayoutContext layout)
    {
        if (_fixed.Count == 0) return;
        // The document canvas is below all authored layers. Normal flow uses layer zero.
        tree.Root.Set(new ZIndexComponent(int.MinValue));
        int negativeLayer = int.MinValue + 1, positiveLayer = 1;
        foreach (var box in _fixed.OrderBy(box => box.Position.ZIndex))
        {
            if (box.Position.ZIndex < 0) box.Arrange(tree.Root, viewport, layout, ref negativeLayer);
            else box.Arrange(tree.Root, viewport, layout, ref positiveLayer);
        }
    }

    private Node BuildBox(IElement element, StyledElement styled, List<FixedBox> fixedBoxes, TableColumns? table = null)
    {
        var node = BuildContent(element, styled, fixedBoxes, table, out var size);
        if (size is null) return node;
        var style = styled.Style;
        var wrapper = tree.CreateNode();
        wrapper.SetLayoutElement(new BoxElement(), size);
        wrapper.Set(new PropertySet<LayoutProps, LayoutPropsPatch>(LayoutProps.Default with { Margin = style.Box.Margin }));
        node.Set(new PropertySet<LayoutProps, LayoutPropsPatch>(style.Box with { Margin = Margin.None }));
        wrapper.AddChild(node);
        return wrapper;
    }

    private Node BuildContent(IElement element, StyledElement styled, List<FixedBox> fixedBoxes, TableColumns? table, out SizedBox? size)
    {
        var style = styled.Style;
        if (style.Display is "table" or "inline-table") table = new TableColumns();
        bool row = table is not null && style.Display == "table-row";
        var childTable = style.Display is "table" or "inline-table" or "table-row-group" or "table-header-group" or "table-footer-group" ? table : null;
        var node = tree.CreateNode();
        if (element == reveal) _targetNode = node;
        var image = element is IHtmlImageElement img ? images.Find(img) : null;
        if (image is not null)
        {
            style = style with
            {
                Width = ImageDimension(style.Width, element.GetAttribute("width")),
                Height = ImageDimension(style.Height, element.GetAttribute("height"))
            };
        }
        var children = new List<Node>();
        node.Set(new PropertySet<LayoutProps, LayoutPropsPatch>(style.Box));
        var paint = element == _canvasBackgroundSource ? style.Paint with { BackgroundColor = RgbaColor.Transparent } : style.Paint;
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(paint));
        node.SetLayoutElement(new BoxElement(), row ? new TableRow(table!) : style.Layout);

        var inline = new InlineBoxRun(tree, style.TextAlign, SetTextTarget);
        List<Node>? floats = null;
        string? floatSide = null;

        void Flush()
        {
            if (inline.Flush() is { } block) children.Add(block);
        }

        void FlushFloats()
        {
            if (floats is null) return;
            var group = tree.CreateNode();
            group.SetLayoutElement(new BoxElement(), new InlineFlow("", FromRight: floatSide == "right"));
            for (int i = floats.Count - 1; i >= 0; i--) group.AddChild(floats[i]);
            children.Add(group);
            floats = null;
        }

        void Visit(INode source, StyledElement parent, bool separateItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source is IText text)
            {
                if (floats is not null && string.IsNullOrWhiteSpace(text.Data)) return;
                FlushFloats();
                inline.Text.Append(text.Data, parent.Style.Ink, parent.Style.Preformatted);
                return;
            }
            if (source is not IElement child) return;
            if (child is IHtmlDialogElement dialog && modals.Any(modal => modal.Element == dialog)) return;
            var styledChild = ReadStyle(child, parent.Style.Ink, parent.Declarations,
                forceBox: separateItems || child is IHtmlImageElement);
            var childStyle = styledChild.Style;
            if (childStyle.Hidden || child.HasAttribute("hidden") || child is IHtmlInputElement { Type: "hidden" } || child.LocalName is "script" or "style" or "template") return;
            if (childStyle.Fixed is { } position)
            {
                var nested = new List<FixedBox>();
                var overlay = BuildOverlay(child, styledChild, nested);
                fixedBoxes.Add(new FixedBox(overlay.Node, overlay.Size, position, nested));
                return;
            }
            if (!separateItems && childStyle.Float is "left" or "right")
            {
                Flush();
                if (floatSide != childStyle.Float || childStyle.Clear == "both" || childStyle.Clear == floatSide)
                    FlushFloats();
                floatSide = childStyle.Float;
                (floats ??= []).Add(BuildBox(child, styledChild, fixedBoxes));
                return;
            }
            FlushFloats();
            if (!separateItems && childStyle.AtomicInline)
            {
                inline.AddBox(BuildBox(child, styledChild, fixedBoxes));
                return;
            }
            if (child.LocalName == "br")
            {
                inline.Text.Break();
                return;
            }
            if (separateItems || !childStyle.Inline || (child is IHtmlImageElement imgChild && images.Find(imgChild) is not null))
            {
                Flush();
                var box = BuildBox(child, styledChild, fixedBoxes, childTable);
                if (row && int.TryParse(child.GetAttribute("colspan"), out int span) && span > 1)
                    box.Set(new TableCellSpan(Math.Min(span, 1000)));
                children.Add(box);
                if (child is IHtmlImageElement && _targetNode is null && reveal?.Contains(child) == true)
                    _targetNode = box;
                return;
            }
            if (child == reveal) inline.MarkTarget();
            if (AppendControl(child, childStyle.Ink, inline.Text)) return;
            foreach (var item in child.ChildNodes)
                Visit(item, styledChild, false);
        }

        if (image is not null)
        {
            node.SetLayoutElement(new BoxElement(), LeafLayout.Instance);
            node.Set(new CanvasComponent(new CanvasCommandList(), new AsciiImagePainter(image, style.Ink.Style, cancellationToken)));
        }
        else if (!AppendControl(element, style.Ink, inline.Text))
        {
            foreach (var child in element.ChildNodes)
                Visit(child, styled, style.SeparateItems || row);
        }
        Flush();
        FlushFloats();
        // Node.AddChild prepends. Link once in reverse to preserve DOM order.
        for (int i = children.Count - 1; i >= 0; i--)
            node.AddChild(children[i]);

        if (row) table!.Add(node);
        size = image is null && style.Width.IsAuto && style.Height.IsAuto ? null :
            new SizedBox(style.Width, style.Height, style.BorderBox ? Padding.None : style.Box.Padding,
                style.BorderBox ? Border.None : style.Box.Border, image is null ? null : new Size(image.Width, image.Height));
        return node;
    }

    private void SetTextTarget(Node node, InlineParagraph paragraph, int glyph) =>
        (_targetNode, _targetParagraph, _targetGlyph) = (node, paragraph, glyph);

    private static LengthValue ImageDimension(LengthValue css, string? attribute) =>
        css.IsAuto && int.TryParse(attribute, out var pixels) && pixels >= 0
            ? LengthValue.FromUnits("px", pixels) : css;

    private ICssStyleDeclaration ReadDeclarations(IElement element, ICssStyleDeclaration? parent)
    {
        if (parent is null) return styles.GetDeclarations(element);

        var css = styles.ComputeCascadedStyle(element, parent);
        // Explicit inherit can find a value beyond a parent that lacks a non-inherited property.
        foreach (var property in css)
        {
            if (!property.CanBeInherited && property.IsInherited)
                return styles.GetDeclarations(element);
        }
        return css;
    }

    private StyledElement ReadStyle(IElement element, Ink parent, ICssStyleDeclaration? parentCss = null, bool forceBox = true)
    {
        var css = ReadDeclarations(element, parentCss);
        var style = elementStyles?.Read(element, css, parent, forceBox) ?? ElementStyle.Read(css, parent, forceBox);
        // Older table-based pages pair CSS text colors with HTML background and
        // width hints. Author CSS (even an explicit transparent or auto) wins.
        if (element.LocalName is "body" or "table" or "thead" or "tbody" or "tfoot" or "tr" or "th" or "td")
        {
            if (element.GetAttribute("bgcolor") is { } hint && style.Paint.BackgroundColor.A == 0 &&
                CssColorParser.TryParse(hint, out var color) &&
                styles.ComputeExplicitStyle(element).GetPropertyValue("background-color").Length == 0)
                style = style with { Paint = style.Paint with { BackgroundColor = color }, Ink = style.Ink with { Background = color } };
            if (element.LocalName == "table" && style.Width.IsAuto && element.GetAttribute("width") is { } width &&
                styles.ComputeExplicitStyle(element).GetPropertyValue("width").Length == 0)
            {
                if (int.TryParse(width, out int pixels) && pixels >= 0) style = style with { Width = LengthValue.FromUnits("px", pixels) };
                else if (width.EndsWith('%') && CssWidthParser.TryParse(width, out var percent)) style = style with { Width = percent };
            }
        }
        if (element.LocalName == "center" && style.Display == "block" && style.TextAlign == "center")
            style = style with { Layout = new LinearLayout(Axis.Column, Wrap.None, Alignment.Center, Distribution.Start) };
        style = animations.Apply(element, styles, css, style, parent);
        if (element.IsFocused || parent.Style.HasFlag(TextStyle.Inverse))
            style = style with { Ink = style.Ink with { Style = style.Ink.Style | TextStyle.Inverse } };
        return new(style, css);
    }

    private static bool AppendControl(IElement element, Ink ink, InlineParagraph paragraph)
    {
        if (element.LocalName == "img")
        {
            paragraph.Append(element.GetAttribute("alt") ?? "", ink, false);
            return true;
        }
        if (element is not IHtmlInputElement input) return false;
        if (DocumentKeyboard.IsTextField(input))
        {
            paragraph.Append("[", ink, true);
            var text = input.Value;
            if (input.IsFocused)
            {
                int caret = Math.Clamp(input.SelectionEnd, 0, text.Length);
                int length = caret == text.Length ? 0 : char.IsSurrogatePair(text, caret) ? 2 : 1;
                var cursorInk = ink with { Style = ink.Style ^ TextStyle.Inverse };
                paragraph.Append(Display(text[..caret]), ink, true);
                paragraph.Append(length == 0 ? "▏" : Display(text.Substring(caret, length)), cursorInk, true);
                paragraph.Append(Display(text[(caret + length)..]), ink, true);
            }
            else
            {
                paragraph.Append(text.Length == 0 ? input.Placeholder ?? "" : Display(text), ink, true);
            }
            paragraph.Append("]", ink, true);
            string Display(string value) => input.Type == "password" ? new string('•', value.EnumerateRunes().Count()) : value;
        }
        else if (input.Type == "checkbox")
            paragraph.Append(input.IsChecked ? "[x]" : "[ ]", ink, true);
        else if (input.Type is "button" or "submit" or "reset")
            paragraph.Append(input.Value.Length == 0 ? input.Type : input.Value, ink, false);
        return true;
    }
}

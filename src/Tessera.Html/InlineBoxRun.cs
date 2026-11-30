using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.Canvas;

namespace Tessera.Html;

// Keep ordinary paragraphs as one text node. Only split a paragraph into words
// when an atomic box needs to participate in its line breaking.
internal sealed class InlineBoxRun(RenderTree tree, string align, Action<Node, InlineParagraph, int> reveal)
{
    public InlineParagraph Text { get; private set; } = new(align);
    private int? _targetGlyph;
    private List<Node>? _boxes;
    private readonly List<InlineSpacing> _spacing = [];
    private InlineSpacing _pending;

    public void MarkTarget() => _targetGlyph = Text.NextGlyph;

    public void AddBox(Node box)
    {
        _boxes ??= [];
        AddWords();
        _boxes.Add(box);
        _spacing.Add(_pending);
        _pending = default;
    }

    public Node? Flush()
    {
        Node? result = null;
        if (_boxes is not null)
        {
            AddWords();
            var flow = tree.CreateNode();
            flow.SetLayoutElement(new BoxElement(), new InlineFlow(align, _spacing.ToArray()));
            for (var i = _boxes.Count - 1; i >= 0; i--) flow.AddChild(_boxes[i]);
            result = flow;
            _boxes = null;
            _spacing.Clear();
            _pending = default;
        }
        else if (Text.HasContent)
        {
            var node = TextNode(Text);
            if (_targetGlyph is { } glyph) reveal(node, Text, glyph);
            result = node;
        }
        Text = new InlineParagraph(align);
        _targetGlyph = null;
        return result;
    }

    private Node TextNode(InlineParagraph text)
    {
        var node = tree.CreateNode();
        node.SetLayoutElement(text, LeafLayout.Instance);
        node.Set(new CanvasComponent(new CanvasCommandList(), text));
        return node;
    }

    private void AddWords()
    {
        foreach (var (word, start, before) in Text.Words())
        {
            var child = TextNode(word);
            if (_targetGlyph is { } glyph && start <= glyph) reveal(child, word, glyph - start);
            _spacing.Add(new(Math.Max(_pending.Spaces, before.Spaces), _pending.Breaks + before.Breaks));
            _boxes!.Add(child);
            _pending = default;
        }
        _pending = new(Text.TrailingSpace || (!Text.HasContent && Text.LeadingSpace) ? 1 : 0,
            _pending.Breaks + Text.TrailingBreaks);
        Text = new InlineParagraph(align);
        _targetGlyph = null;
    }
}

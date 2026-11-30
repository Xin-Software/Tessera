using System.Text;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Html;

internal readonly record struct Ink(RgbaColor Foreground, RgbaColor? Background, TextStyle Style);
internal readonly record struct Glyph(Rune Rune, Ink Ink);

/// <summary>Shares line breaking between layout measurement and painting, including across inline element boundaries.</summary>
internal sealed class InlineParagraph(string alignment) : ICanvasPainter, ILayoutElement
{
    private readonly List<Glyph> _glyphs = [];
    private bool _pendingSpace;
    private int _lineWidth;
    private List<(int Start, int Count)>? _lines;

    public bool LeadingSpace { get; private set; }
    public bool TrailingSpace => _pendingSpace;

    public IEnumerable<(InlineParagraph Word, int Start, InlineSpacing Before)> Words()
    {
        int spaces = LeadingSpace ? 1 : 0, breaks = 0;
        for (int i = 0; i < _glyphs.Count;)
        {
            if (_glyphs[i].Rune.Value == ' ') { spaces++; i++; continue; }
            if (_glyphs[i].Rune.Value == '\n') { spaces = 0; breaks++; i++; continue; }
            int start = i;
            var word = new InlineParagraph("");
            while (i < _glyphs.Count && _glyphs[i].Rune.Value is not (' ' or '\n'))
                word._glyphs.Add(_glyphs[i++]);
            yield return (word, start, new(spaces, breaks));
            spaces = breaks = 0;
        }
    }

    public int TrailingBreaks
    {
        get
        {
            int i = _glyphs.Count;
            while (i > 0 && _glyphs[i - 1].Rune.Value == '\n') i--;
            return _glyphs.Count - i;
        }
    }

    public int NextGlyph => _glyphs.Count + (_pendingSpace ? 1 : 0);

    public int LineAt(int glyph, int width)
    {
        var lines = Lines(width);
        int row = lines.FindIndex(line => glyph < line.Start + line.Count);
        return row < 0 ? Math.Max(0, lines.Count - 1) : row;
    }

    public bool HasContent => _glyphs.Count > 0;

    public void Append(string text, Ink ink, bool preserve)
    {
        _lines = null;
        foreach (var rune in text.EnumerateRunes())
        {
            if (!preserve && rune.Value is ' ' or '\t' or '\r' or '\n' or '\f')
            {
                if (_glyphs.Count == 0) LeadingSpace = true;
                _pendingSpace = _glyphs.Count > 0 && _glyphs[^1].Rune.Value != '\n';
                continue;
            }
            if (_pendingSpace)
                _glyphs.Add(new Glyph(new Rune(' '), ink));
            _pendingSpace = false;
            _glyphs.Add(new Glyph(rune, ink));
        }
    }

    public void Break()
    {
        _lines = null;
        _pendingSpace = false;
        _glyphs.Add(new Glyph(new Rune('\n'), default));
    }

    public Size Measure(BoxConstraints constraints)
    {
        var lines = Lines(constraints.Width.Max);
        return new Size(lines.Count == 0 ? 0 : lines.Max(l => l.Count), constraints.Height.Clamp(lines.Count));
    }

    public void Paint(in CanvasPaintContext context, CanvasCommandList commands)
    {
        commands.Reset();
        var lines = Lines(context.Width);
        for (int y = 0; y < Math.Min(context.Height, lines.Count); y++)
        {
            var (start, count) = lines[y];
            var offset = alignment switch
            {
                "center" => (context.Width - count) / 2,
                "end" or "right" => context.Width - count,
                _ => 0
            };
            for (int i = 0; i < count;)
            {
                var ink = _glyphs[start + i].Ink;
                int first = i;
                var run = new StringBuilder();
                while (i < count && _glyphs[start + i].Ink == ink)
                    run.Append(_glyphs[start + i++].Rune.ToString());
                commands.Write(offset + first, y, run.ToString(), ink.Foreground, ink.Background, ink.Style);
            }
        }
    }

    private List<(int Start, int Count)> Lines(int width)
    {
        if (_lines is not null && width == _lineWidth)
            return _lines;

        _lineWidth = width;
        return _lines = BreakLines(width);
    }

    private List<(int Start, int Count)> BreakLines(int width)
    {
        var lines = new List<(int Start, int Count)>();
        if (width <= 0) return lines;
        int start = 0;
        while (start < _glyphs.Count)
        {
            int end = start;
            int lastSpace = -1;
            while (end < _glyphs.Count && end - start < width && _glyphs[end].Rune.Value != '\n')
            {
                if (_glyphs[end].Rune.Value == ' ') lastSpace = end;
                end++;
            }
            int next = end;
            if (end < _glyphs.Count)
            {
                if (_glyphs[end].Rune.Value is '\n' or ' ')
                    next++;
                else if (lastSpace > start)
                {
                    end = lastSpace;
                    next = end + 1;
                }
            }
            lines.Add((start, end - start));
            start = next;
        }
        return lines;
    }
}

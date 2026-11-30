using System.Text;

namespace Tessera.Demo.Desktui.Apps.TextEditor;

// Offsets refer to the original UTF-16 string. CRLF and surrogate pairs are each one editing step.
internal sealed class TextBuffer
{
    private readonly List<int> _starts = [0];
    private readonly Stack<Edit> _undo = [], _redo = [];
    private readonly record struct Edit(int Start, string Removed, string Inserted);
    private int _anchor, _preferredColumn = -1;

    public string Text { get; private set; } = "";
    public int Caret { get; private set; }
    public int Line => LineAt(Caret);
    public int Column => VisualColumn(Line, Caret);
    public int LineCount => _starts.Count;
    public int SelectionStart => Math.Min(_anchor, Caret);
    public int SelectionEnd => Math.Max(_anchor, Caret);

    public void Reset(string text)
    {
        Text = text;
        _anchor = Caret = 0;
        _preferredColumn = -1;
        _undo.Clear();
        _redo.Clear();
        IndexLines();
    }

    private void IndexLines()
    {
        _starts.Clear();
        _starts.Add(0);
        for (int i = 0; i < Text.Length; i++)
        {
            if (Text[i] is not ('\r' or '\n')) continue;
            if (Text[i] == '\r' && i + 1 < Text.Length && Text[i + 1] == '\n') i++;
            _starts.Add(i + 1);
        }
    }

    private int LineAt(int offset)
    {
        int index = _starts.BinarySearch(offset);
        return index >= 0 ? index : ~index - 1;
    }
    private int End(int line) => line + 1 == LineCount ? Text.Length : Previous(_starts[line + 1]);
    private int Previous(int pos) => pos < 2 ? Math.Max(0, pos - 1) :
        pos - (Text.AsSpan(pos - 2, 2).SequenceEqual("\r\n") || char.IsSurrogatePair(Text, pos - 2) ? 2 : 1);
    private int Next(int pos) => pos >= Text.Length ? pos :
        pos + (Text.AsSpan(pos).StartsWith("\r\n") || char.IsSurrogatePair(Text, pos) ? 2 : 1);
    private int CellWidth(int offset, int column) => Text[offset] == '\t' ? 4 - column % 4 : 1;

    private int VisualColumn(int line, int offset)
    {
        int col = 0;
        for (int i = _starts[line]; i < offset; i = Next(i)) col += CellWidth(i, col);
        return col;
    }

    public void Move(string key, bool extend, bool control, int page)
    {
        int line = Line;
        if (key is "ArrowUp" or "ArrowDown" or "PageUp" or "PageDown")
        {
            if (_preferredColumn < 0) _preferredColumn = Column;
            int delta = key switch { "ArrowUp" => -1, "ArrowDown" => 1, "PageUp" => -page, _ => page };
            line = Math.Clamp(line + delta, 0, LineCount - 1);
            Caret = _starts[line];
            int col = 0, end = End(line);
            while (Caret < end && col + CellWidth(Caret, col) <= _preferredColumn)
            {
                col += CellWidth(Caret, col);
                Caret = Next(Caret);
            }
        }
        else
        {
            Caret = key switch
            {
                "ArrowLeft" when !extend && _anchor != Caret => SelectionStart,
                "ArrowRight" when !extend && _anchor != Caret => SelectionEnd,
                "ArrowLeft" => Previous(Caret), "ArrowRight" => Next(Caret),
                "Home" => control ? 0 : _starts[line], "End" => control ? Text.Length : End(line),
                _ => Caret
            };
            _preferredColumn = -1;
        }
        if (!extend) _anchor = Caret;
    }

    public void SelectAll() { _anchor = 0; Caret = Text.Length; _preferredColumn = -1; }

    public void InsertNewline()
    {
        int line = LineAt(SelectionStart);
        if (line == LineCount - 1 && line > 0) line--;
        Insert(line + 1 < LineCount ? Text[End(line).._starts[line + 1]] : Environment.NewLine);
    }

    public void Delete(bool backward)
    {
        if (_anchor == Caret) _anchor = backward ? Previous(Caret) : Next(Caret);
        Insert("");
    }

    public void Insert(string value)
    {
        var edit = new Edit(SelectionStart, Text[SelectionStart..SelectionEnd], value);
        if (edit.Inserted.Length == 0 && edit.Removed.Length == 0) return;
        Apply(edit.Start, edit.Removed.Length, edit.Inserted);
        _undo.Push(edit);
        _redo.Clear();
    }

    public void Undo()
    {
        if (!_undo.TryPop(out var edit)) return;
        Apply(edit.Start, edit.Inserted.Length, edit.Removed);
        _redo.Push(edit);
    }

    public void Redo()
    {
        if (!_redo.TryPop(out var edit)) return;
        Apply(edit.Start, edit.Removed.Length, edit.Inserted);
        _undo.Push(edit);
    }

    private void Apply(int start, int count, string value)
    {
        Text = string.Concat(Text.AsSpan(0, start), value, Text.AsSpan(start + count));
        Caret = _anchor = start + value.Length;
        _preferredColumn = -1;
        IndexLines();
    }

    public IEnumerable<(string Text, string Style)> VisibleLine(int line, int left, int width)
    {
        var text = new StringBuilder(width);
        string style = "";
        int end = End(line), column = 0;
        for (int pos = _starts[line]; pos <= end && column < left + width;)
        {
            int cells = pos == end ? 1 : CellWidth(pos, column);
            int visible = Math.Min(column + cells, left + width) - Math.Max(column, left);
            if (visible > 0)
            {
                string nextStyle = pos == Caret ? "edit-cursor" :
                    pos >= SelectionStart && pos < SelectionEnd ? "selection" : "";
                if (style != nextStyle && text.Length > 0) { yield return (text.ToString(), style); text.Clear(); }
                style = nextStyle;
                if (pos == end || Text[pos] == '\t') text.Append(' ', visible);
                else text.Append(Text, pos, Next(pos) - pos);
            }
            if (pos == end) break;
            pos = Next(pos);
            column += cells;
        }
        if (text.Length > 0) yield return (text.ToString(), style);
    }
}

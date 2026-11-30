using System.Globalization;
using System.Runtime.CompilerServices;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;

namespace Tessera.Html;

internal sealed class ElementStyleCache
{
    private const int ElementLimit = 1024;
    private const int DeclarationLimit = 32;
    private const int DeclarationTextLimit = 256;
    private readonly ConditionalWeakTable<IElement, Entry> _entries = new();
    private int _admittedElements;

    public void BeginFrame()
    {
        if (_admittedElements < ElementLimit) return;

        // Collected elements no longer occupy the weak table.
        _admittedElements = 0;
        foreach (var _ in _entries)
            _admittedElements++;
    }

    public ElementStyle Read(IElement element, ICssStyleDeclaration css, Ink parent, bool forceBox)
    {
        // Read the live cascade on every frame. Reuse only the translation to Tessera properties.
        var culture = CultureInfo.CurrentCulture;
        if (!culture.IsReadOnly || css.Length > DeclarationLimit)
            return ElementStyle.Read(css, parent, forceBox);

        bool known = _entries.TryGetValue(element, out var previous);
        if (previous is not null && previous.Matches(css, parent, forceBox, culture))
            return previous.Style;

        var style = ElementStyle.Read(css, parent, forceBox);
        if (!known && _admittedElements == ElementLimit)
            return style;

        var declarations = new Declaration[css.Length];
        int index = 0;
        foreach (var property in css)
        {
            // AngleSharp can synthesize a longhand from the typed value of a shorthand.
            if (property.IsShorthand || property.Name.Length > DeclarationTextLimit)
                return style;
            var value = property.Value;
            if (value.Length > DeclarationTextLimit)
                return style;
            declarations[index++] = new(property.Name, value);
        }

        if (known) _entries.Remove(element);
        else _admittedElements++;
        _entries.Add(element, new(declarations, parent, forceBox, culture, style));
        return style;
    }

    private readonly record struct Declaration(string Name, string Value);

    private sealed record Entry(Declaration[] Declarations, Ink Parent, bool ForceBox, CultureInfo Culture, ElementStyle Style)
    {
        public bool Matches(ICssStyleDeclaration css, Ink parent, bool forceBox, CultureInfo culture)
        {
            if (parent != Parent || forceBox != ForceBox || !ReferenceEquals(culture, Culture) || css.Length != Declarations.Length)
                return false;

            int index = 0;
            foreach (var property in css)
            {
                var declaration = Declarations[index++];
                if (property.IsShorthand || property.Name != declaration.Name || property.Value != declaration.Value)
                    return false;
            }

            return true;
        }
    }
}

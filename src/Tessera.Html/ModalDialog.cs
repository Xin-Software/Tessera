using AngleSharp.Html.Dom;

namespace Tessera.Html;

internal sealed class ModalDialog(IHtmlDialogElement element, IHtmlElement? opener)
{
    public IHtmlDialogElement Element { get; } = element;
    public IHtmlElement? Opener { get; set; } = opener;
    public IHtmlElement? Reveal { get; set; }
    public int ScrollTop { get; set; }
    public int VisibleRows { get; set; }
    public int MaxScroll { get; set; }
}

using System.Net;
using AngleSharp.Dom;
using AngleSharp.Dom.Events;
using AngleSharp.Html.Dom;

namespace Tessera.Html;

/// <summary>A cancelable DOM submit event. The submitter is null for submission without a button.</summary>
public sealed class HtmlFormSubmitEvent : Event
{
    internal HtmlFormSubmitEvent(IHtmlFormElement form, IHtmlElement? submitter) : base("submit", true, true)
        => (Form, Submitter) = (form, submitter);

    public IHtmlFormElement Form { get; }
    public IHtmlElement? Submitter { get; }
    public string Method => (Submitter?.GetAttribute("formmethod") ?? Form.GetAttribute("method"))?.ToLowerInvariant() switch
    {
        "post" => "post",
        "dialog" => "dialog",
        _ => "get"
    };

    /// <summary>Builds the destination of a GET submission from the current successful controls.</summary>
    public Uri? GetNavigationAddress()
    {
        if (Method != "get") return null;
        var action = Submitter?.GetAttribute("formaction") ?? Form.GetAttribute("action");
        var address = string.IsNullOrEmpty(action) ? Form.Owner!.DocumentUri : action;
        if (!Uri.TryCreate(Form.BaseUri, UriKind.Absolute, out var basis) ||
            !Uri.TryCreate(basis, address, out var target)) return null;
        var query = string.Join("&", Entries().Select(pair =>
            WebUtility.UrlEncode(pair.Key.ReplaceLineEndings("\r\n")) + "=" + WebUtility.UrlEncode(pair.Value.ReplaceLineEndings("\r\n"))));
        return new UriBuilder(target) { Query = query }.Uri;
    }

    private IEnumerable<KeyValuePair<string, string>> Entries()
    {
        foreach (var field in Form.Elements)
        {
            var name = field.GetAttribute("name");
            if (string.IsNullOrEmpty(name) || field.Matches(":disabled") || field.Closest("datalist") is not null) continue;
            switch (field)
            {
                case IHtmlInputElement { Type: "button" or "reset" or "image" or "file" }: break;
                case IHtmlInputElement { Type: "checkbox" or "radio", IsChecked: false }: break;
                case IHtmlInputElement { Type: "submit" } when field != Submitter: break;
                case IHtmlInputElement input:
                    yield return new(name, input.Value);
                    break;
                case IHtmlButtonElement button when button == Submitter:
                    yield return new(name, button.Value);
                    break;
                case IHtmlTextAreaElement area:
                    yield return new(name, area.Value);
                    break;
                case IHtmlSelectElement select:
                    foreach (var option in select.SelectedOptions)
                        if (!option.Matches(":disabled")) yield return new(name, option.Value);
                    break;
            }
        }
    }
}

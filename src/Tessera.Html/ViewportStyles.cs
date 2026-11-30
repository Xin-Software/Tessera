using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Io;

namespace Tessera.Html;

// AngleSharp preserves range expressions in the CSSOM, but its matcher expects
// min/max features. Translate only media lists and let it handle the cascade.
internal sealed partial class ViewportStyles : IStylingService
{
    private readonly IStylingService _css = new CssStylingService();
    public bool SupportsType(string type) => _css.SupportsType(type);

    public async Task<IStyleSheet> ParseStylesheetAsync(IResponse response, StyleOptions options, CancellationToken token)
    {
        var sheet = await _css.ParseStylesheetAsync(response, options, token);
        if (sheet is ICssStyleSheet css) NormalizeRules(css.Rules);
        return sheet;
    }

    private static void NormalizeRules(ICssRuleList rules)
    {
        foreach (var rule in rules)
        {
            if (rule is ICssMediaRule media) Normalize(media.Media);
            if (rule is ICssGroupingRule group) NormalizeRules(group.Rules);
        }
    }

    public static IStyleCollection For(IDocument document, IRenderDevice device)
    {
        // The link/style processor sets the element's media list after parsing the sheet.
        foreach (var sheet in document.StyleSheets)
            if (sheet.Media.Length > 0) Normalize(sheet.Media);
        return document.DefaultView!.GetStyleCollection(device);
    }

    private static void Normalize(IMediaList media)
    {
        var text = media.MediaText;
        if (!text.Contains("<=") && !text.Contains(">=")) return;
        var normalized = Range().Replace(text, match =>
        {
            bool minimum = match.Groups["op"].Value == ">=";
            if (match.Groups["reverse"].Success) minimum = !minimum;
            return $"({(minimum ? "min" : "max")}-{match.Groups["axis"].Value}:{match.Groups["size"].Value})";
        });
        if (normalized != text) media.MediaText = normalized;
    }

    [GeneratedRegex("""\(\s*(?:(?<axis>width|height)\s*(?<op><=|>=)\s*(?<size>[\d.]+(?:px|em|rem)?)|(?<reverse>(?<size>[\d.]+(?:px|em|rem)?)\s*(?<op><=|>=)\s*(?<axis>width|height)))\s*\)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Range();
}

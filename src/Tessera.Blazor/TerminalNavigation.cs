using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Tessera.Html;

namespace Tessera.Blazor;

internal sealed class TerminalNavigation : NavigationManager, INavigationInterception, IScrollToLocationHash
{
    internal const string AppAddress = "https://tessera.local/";
    public string? ScrollTarget { get; private set; }
    public bool LocationChangedSincePaint { get; set; }

    public TerminalNavigation(HtmlTerminalSession session)
    {
        Initialize(AppAddress, AppAddress);
        session.LinkActivated += Follow;
    }

    private void Follow(string href)
    {
        if (System.Uri.TryCreate(href, UriKind.Absolute, out var target) && new Uri(BaseUri).IsBaseOf(target))
            NavigateTo(href);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
        var target = ToAbsoluteUri(uri);
        if (!new Uri(BaseUri).IsBaseOf(target))
            throw new NotSupportedException($"Terminal components can navigate within {BaseUri}.");
        Uri = target.AbsoluteUri;
        HistoryEntryState = options.HistoryEntryState;
        LocationChangedSincePaint = true;
        NotifyLocationChanged(false);
    }

    public Task EnableNavigationInterceptionAsync() => Task.CompletedTask;

    public Task RefreshScrollPositionForHash(string location)
    {
        var fragment = ToAbsoluteUri(location).Fragment;
        ScrollTarget = fragment.Length > 1 ? System.Uri.UnescapeDataString(fragment[1..]) : null;
        return Task.CompletedTask;
    }
}

using System.Runtime.ExceptionServices;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Tessera.Html;

namespace Tessera.Blazor;

internal sealed class ComponentDomRenderer : Renderer
{
    private readonly HtmlTerminalSession _session;
    private readonly Document _document;
    private readonly Dictionary<int, DomChildren> _roots = [];
    private readonly DomAttributes _attributes;
    private ExceptionDispatchInfo? _error;
    private long _checkedImageVersion;
    private bool _hadImages;

    public ComponentDomRenderer(IServiceProvider services, ILoggerFactory logging, HtmlTerminalSession session)
        : base(services, logging)
    {
        _session = session;
        _document = (Document)session.Document;
        _checkedImageVersion = _document.MutationVersion;
        Dispatcher = services.GetRequiredService<Dispatcher>();
        ElementReferenceContext = new WebElementReferenceContext(services.GetRequiredService<IJSRuntime>());
        services.GetRequiredService<TerminalDom>().Context = ElementReferenceContext;
        _attributes = new((id, field, args) => ObserveAsync(DispatchEventAsync(id, field, args)));
    }

    public override Dispatcher Dispatcher { get; }
    protected override RendererInfo RendererInfo { get; } = new("Tessera", isInteractive: true);
    public event Action? Updated;

    public void Mount<T>(ParameterView parameters) where T : IComponent
    {
        var id = AssignRootComponentId(InstantiateComponent(typeof(T)));
        _roots.Add(id, new(_session.Document.Body!));
        // Async initialization can render a loading state and await further input.
        _ = ObserveAsync(RenderRootComponentAsync(id, parameters));
        CheckError();
    }

    public void CheckError() => _error?.Throw();
    protected override void HandleException(Exception exception)
    {
        _error ??= ExceptionDispatchInfo.Capture(exception);
        Updated?.Invoke();
    }

    private async Task ObserveAsync(Task callback)
    {
        try { await callback; }
        catch (Exception ex) { HandleException(ex); }
    }

    protected override Task UpdateDisplayAsync(in RenderBatch batch)
    {
        var active = _document.ActiveElement as IHtmlElement;
        bool imageSourcesMayHaveChanged = ImageSourcesMayHaveChanged;
        for (int i = 0; i < batch.UpdatedComponents.Count; i++)
            imageSourcesMayHaveChanged |= Apply(batch.UpdatedComponents.Array[i], batch.ReferenceFrames.Array);
        for (int i = 0; i < batch.DisposedComponentIDs.Count; i++)
            _roots.Remove(batch.DisposedComponentIDs.Array[i]);
        // Advance past edits that cannot affect image sources. Focus callbacks can still change the DOM.
        if (!imageSourcesMayHaveChanged) _checkedImageVersion = _document.MutationVersion;
        if (active is not null && !active.IsFocused && _document.Contains(active))
            _session.Focus(active);
        Updated?.Invoke();
        return RefreshImagesIfNeededAsync();
    }

    public bool ImageSourcesMayHaveChanged => _checkedImageVersion != _document.MutationVersion;

    public Task RefreshImagesIfNeededAsync(CancellationToken cancellationToken = default) =>
        ImageSourcesMayHaveChanged ? RefreshImagesAsync(cancellationToken) : Task.CompletedTask;

    private async Task RefreshImagesAsync(CancellationToken cancellationToken)
    {
        long version = _document.MutationVersion;
        bool hasImages = _document.Images.Length != 0;
        if (_hadImages || hasImages)
            await _session.RefreshImagesAsync(cancellationToken);
        _hadImages = hasImages;
        _checkedImageVersion = version;
    }

    private static bool IsImageSourceAttribute(IElement element, string name) =>
        element is IHtmlImageElement && name.Equals("src", StringComparison.OrdinalIgnoreCase) ||
        element is IHtmlBaseElement && name.Equals("href", StringComparison.OrdinalIgnoreCase);

    private bool Apply(RenderTreeDiff diff, RenderTreeFrame[] frames)
    {
        var parent = _roots[diff.ComponentId];
        var ancestors = new Stack<DomChildren>();
        List<(int, int)>? moves = null;
        bool imageSourcesMayHaveChanged = false;
        foreach (var edit in diff.Edits)
        {
            int index = edit.SiblingIndex;
            switch (edit.Type)
            {
                case RenderTreeEditType.PrependFrame:
                    imageSourcesMayHaveChanged |= frames[edit.ReferenceFrameIndex].FrameType != RenderTreeFrameType.Text;
                    Insert(diff.ComponentId, parent, ref index, frames, edit.ReferenceFrameIndex);
                    break;
                case RenderTreeEditType.RemoveFrame:
                    imageSourcesMayHaveChanged |= parent.Node(index) is not IText;
                    parent.Remove(index);
                    break;
                case RenderTreeEditType.SetAttribute:
                    var target = (IElement)parent.Node(index);
                    var attribute = frames[edit.ReferenceFrameIndex];
                    _attributes.Set(target, diff.ComponentId, attribute);
                    imageSourcesMayHaveChanged |= IsImageSourceAttribute(target, attribute.AttributeName);
                    break;
                case RenderTreeEditType.RemoveAttribute:
                    var element = (IElement)parent.Node(index);
                    _attributes.Remove(element, edit.RemovedAttributeName!);
                    imageSourcesMayHaveChanged |= IsImageSourceAttribute(element, edit.RemovedAttributeName!);
                    break;
                case RenderTreeEditType.UpdateText:
                    parent.Node(index).TextContent = frames[edit.ReferenceFrameIndex].TextContent;
                    break;
                case RenderTreeEditType.UpdateMarkup:
                    parent.Remove(index);
                    parent.InsertMarkup(index, frames[edit.ReferenceFrameIndex].MarkupContent);
                    imageSourcesMayHaveChanged = true;
                    break;
                case RenderTreeEditType.StepIn:
                    ancestors.Push(parent);
                    parent = parent.Children(index);
                    break;
                case RenderTreeEditType.StepOut:
                    parent = ancestors.Pop();
                    break;
                case RenderTreeEditType.PermutationListEntry:
                    (moves ??= []).Add((index, edit.MoveToSiblingIndex));
                    break;
                case RenderTreeEditType.PermutationListEnd:
                    parent.Permute(moves!);
                    moves = null;
                    imageSourcesMayHaveChanged = true;
                    break;
                default:
                    throw new NotSupportedException($"Unsupported Blazor edit {edit.Type}.");
            }
        }
        return imageSourcesMayHaveChanged;
    }

    // Return the next frame index. Regions expand into their parent's sibling list.
    private int Insert(int owner, DomChildren parent, ref int sibling, RenderTreeFrame[] frames, int index)
    {
        var frame = frames[index];
        switch (frame.FrameType)
        {
            case RenderTreeFrameType.Element:
                var element = _session.Document.CreateElement(frame.ElementName);
                parent.Insert(sibling, element);
                var children = parent.Children(sibling++);
                int child = 0;
                for (int i = index + 1; i < index + frame.ElementSubtreeLength;)
                    i = Insert(owner, children, ref child, frames, i);
                return index + frame.ElementSubtreeLength;
            case RenderTreeFrameType.Attribute:
                _attributes.Set(parent.Parent, owner, frame);
                break;
            case RenderTreeFrameType.Component:
                _roots.Add(frame.ComponentId, parent.InsertRange(sibling++));
                return index + frame.ComponentSubtreeLength;
            case RenderTreeFrameType.Region:
                for (int i = index + 1; i < index + frame.RegionSubtreeLength;)
                    i = Insert(owner, parent, ref sibling, frames, i);
                return index + frame.RegionSubtreeLength;
            case RenderTreeFrameType.Text:
                parent.Insert(sibling++, _session.Document.CreateTextNode(frame.TextContent));
                break;
            case RenderTreeFrameType.Markup:
                parent.InsertMarkup(sibling++, frame.MarkupContent);
                break;
            case RenderTreeFrameType.ElementReferenceCapture:
                TerminalDom.Capture(parent.Parent, frame.ElementReferenceCaptureId);
                break;
            case RenderTreeFrameType.NamedEvent:
                break;
            default:
                throw new NotSupportedException($"Unsupported Blazor frame {frame.FrameType}.");
        }
        return index + 1;
    }
}

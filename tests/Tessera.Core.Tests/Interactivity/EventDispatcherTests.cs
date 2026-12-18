using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Nodes;
using Xunit;

namespace Tessera.Core.Tests.Interactivity;

public sealed class EventDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_WithHandler_ReturnsWhenRootIsNone()
    {
        var dispatcher = new EventDispatcher(new KeyFocusService());
        var ev = new CustomInputEvent(null, InputEventTarget.WithHandler);

        await dispatcher.DispatchAsync(ev, default);
    }

    [Fact]
    public async Task DispatchAsync_WithHandler_ReturnsWhenRootIsDestroyed()
    {
        var graph = new NodeGraph();
        var root = graph.Create();
        graph.Destroy(root);
        Assert.False(root.IsAlive);

        var dispatcher = new EventDispatcher(new KeyFocusService());
        var ev = new CustomInputEvent(null, InputEventTarget.WithHandler);

        await dispatcher.DispatchAsync(ev, root);
    }

    [Fact]
    public async Task DispatchAsync_WithHandler_ContinuesAfterHandlerDestroysCurrentNode()
    {
        var graph = new NodeGraph();
        var root = graph.Create();
        var survivor = graph.Create();
        var current = graph.Create();
        var child = graph.Create();
        var visited = new List<string>();

        // AddChild inserts at the front, so traversal order is current, then survivor.
        root.AddChild(survivor);
        root.AddChild(current);
        current.AddChild(child);

        root.AddHandler(new RecordingHandler("root", visited));
        current.AddHandler(new RecordingHandler("current", visited, () => graph.Destroy(current)));
        child.AddHandler(new RecordingHandler("child", visited));
        survivor.AddHandler(new RecordingHandler("survivor", visited));

        var dispatcher = new EventDispatcher(new KeyFocusService());
        var ev = new CustomInputEvent(null, InputEventTarget.WithHandler);

        await dispatcher.DispatchAsync(ev, root);

        Assert.Equal(["root", "current", "survivor"], visited);
        Assert.False(current.IsAlive);
        Assert.True(child.IsAlive);
        Assert.True(survivor.IsAlive);
    }

    [Fact]
    public async Task DispatchAsync_WithHandler_SkipsQueuedSiblingDestroyedDuringTraversal()
    {
        var graph = new NodeGraph();
        var root = graph.Create();
        var survivor = graph.Create();
        var sibling = graph.Create();
        var killer = graph.Create();
        var visited = new List<string>();

        // AddChild inserts at the front, so traversal order is killer, sibling, survivor.
        root.AddChild(survivor);
        root.AddChild(sibling);
        root.AddChild(killer);

        root.AddHandler(new RecordingHandler("root", visited));
        killer.AddHandler(new RecordingHandler("killer", visited, () => graph.Destroy(sibling)));
        sibling.AddHandler(new RecordingHandler("sibling", visited));
        survivor.AddHandler(new RecordingHandler("survivor", visited));

        var dispatcher = new EventDispatcher(new KeyFocusService());
        var ev = new CustomInputEvent(null, InputEventTarget.WithHandler);

        await dispatcher.DispatchAsync(ev, root);

        Assert.Equal(["root", "killer", "survivor"], visited);
        Assert.False(sibling.IsAlive);
        Assert.True(killer.IsAlive);
        Assert.True(survivor.IsAlive);
    }

    [Fact]
    public async Task DispatchAsync_Bubbling_ReturnsWhenHandlerDestroysCurrentNode()
    {
        var graph = new NodeGraph();
        var parent = graph.Create();
        var current = graph.Create();
        var visited = new List<string>();

        parent.AddChild(current);
        parent.AddHandler(new RecordingHandler("parent", visited));
        current.AddHandler(new RecordingHandler("current", visited, () => graph.Destroy(current)));

        var dispatcher = new EventDispatcher(new KeyFocusService());
        var ev = new CustomInputEvent(null, InputEventTarget.Root, Bubble: true);

        await dispatcher.DispatchAsync(ev, current);

        Assert.Equal(["current"], visited);
        Assert.False(current.IsAlive);
        Assert.True(parent.IsAlive);
    }

    private sealed class RecordingHandler(string name, List<string> log, Action? effect = null)
        : IEventHandler<CustomInputEvent>
    {
        public ValueTask<EventResult> HandleEventAsync(
            CustomInputEvent ev,
            CancellationToken cancellationToken = default)
        {
            log.Add(name);
            effect?.Invoke();
            return ValueTask.FromResult(EventResult.Continue);
        }
    }
}

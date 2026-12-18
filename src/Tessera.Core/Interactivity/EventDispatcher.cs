using Tessera.Core.Interactivity.Events;
using Tessera.Core.Nodes;

namespace Tessera.Core.Interactivity;

public enum DispatchScope
{
    /// <summary>Dispatch to the focused node (via KeyFocusService).</summary>
    KeyFocus,
    /// <summary>Dispatch to root only.</summary>
    Root,
    /// <summary>Dispatch to all nodes that have a handler for the event type.</summary>
    AllWithHandler
}

/// <summary>
/// Dispatches events to node-attached handlers with configurable scope and bubbling.
/// </summary>
public sealed class EventDispatcher
{
    private readonly KeyFocusService _keyFocus;

    public EventDispatcher(KeyFocusService keyFocus)
    {
        _keyFocus = keyFocus ?? throw new ArgumentNullException(nameof(keyFocus));
    }

    /// <summary>
    /// Generic dispatch entry point; reads routing from the event itself.
    /// </summary>
    public async ValueTask DispatchAsync<TEvent>(
        TEvent ev,
        Node root,
        CancellationToken cancellationToken = default)
        where TEvent : struct, IInputEvent
    {
        switch (ev.Target)
        {
            case InputEventTarget.KeyFocus:
                await DispatchToKeyFocusAsync(ev, ev.Bubble, cancellationToken).ConfigureAwait(false);
                break;

            case InputEventTarget.Root:
                await DispatchDirectAsync(ev, root, ev.Bubble, cancellationToken).ConfigureAwait(false);
                break;

            case InputEventTarget.WithHandler:
                await DispatchToAllWithHandlerAsync(ev, root, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    private async ValueTask DispatchToKeyFocusAsync<TEvent>(TEvent ev, bool bubble, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var target = _keyFocus.Focused;
        if (target.IsNone || !target.IsAlive)
            return;

        if (bubble)
            await DispatchBubblingAsync(ev, target, cancellationToken).ConfigureAwait(false);
        else
            await DispatchDirectAsync(ev, target, bubble: false, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask DispatchDirectAsync<TEvent>(TEvent ev, Node target, bool bubble, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        if (target.IsNone || !target.IsAlive)
            return;

        if (bubble)
        {
            await DispatchBubblingAsync(ev, target, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (target.TryGet<EventHandlerList<TEvent>>(out var list))
        {
            if (await InvokeHandlersAsync(ev, list, cancellationToken).ConfigureAwait(false))
                return;
        }
    }

    private async ValueTask DispatchToAllWithHandlerAsync<TEvent>(TEvent ev, Node root, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        if (root.IsNone || !root.IsAlive)
            return;

        var queue = new Queue<Node>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node.IsNone || !node.IsAlive)
                continue;

            if (node.TryGet<EventHandlerList<TEvent>>(out var list))
            {
                var stop = await InvokeHandlersAsync(ev, list, cancellationToken).ConfigureAwait(false);
                if (stop)
                    return; // stop entire traversal if handler requested it
            }

            // A handler can destroy this node. Children calls RequireAlive().
            if (!node.IsAlive)
                continue;

            foreach (var child in node.Children)
                queue.Enqueue(child);
        }
    }

    private async ValueTask DispatchBubblingAsync<TEvent>(TEvent ev, Node target, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var current = target;
        while (!current.IsNone && current.IsAlive)
        {
            if (current.TryGet<EventHandlerList<TEvent>>(out var list))
            {
                var stop = await InvokeHandlersAsync(ev, list, cancellationToken).ConfigureAwait(false);
                if (stop)
                    return;
            }

            // Parent calls RequireAlive(). Stop when a handler destroyed this node.
            if (!current.IsAlive)
                return;

            current = current.Parent;
        }
    }

    private static async ValueTask<bool> InvokeHandlersAsync<TEvent>(
        TEvent ev,
        EventHandlerList<TEvent> list,
        CancellationToken cancellationToken)
        where TEvent : notnull
    {
        foreach (var handler in list.Handlers)
        {
            var result = await handler.HandleEventAsync(ev, cancellationToken).ConfigureAwait(false);
            if (result.StopPropagation)
                return true;
        }

        return false;
    }
}

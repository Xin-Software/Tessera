using Tessera.Core.Interactivity.Events;
using Tessera.Core.Nodes;

namespace Tessera.Core.Interactivity;

public static class EventHandlerExtensions
{
    /// <summary>
    /// Add a handler to a node for the given event type.
    /// </summary>
    public static void AddHandler<TEvent>(this Node node, IEventHandler<TEvent> handler)
        where TEvent : notnull
    {
        if (!node.TryGet<EventHandlerList<TEvent>>(out var list))
        {
            list = new EventHandlerList<TEvent>();
            node.Set(list);
        }
        list.Handlers.Add(handler);
    }
}

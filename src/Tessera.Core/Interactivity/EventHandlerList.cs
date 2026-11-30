using System.Collections.Generic;
using Tessera.Core.Interactivity.Events;

namespace Tessera.Core.Interactivity;

/// <summary>
/// Component that stores handlers for a given event type on a node.
/// </summary>
/// <typeparam name="TEvent">Event type this list handles.</typeparam>
public sealed class EventHandlerList<TEvent>
    where TEvent : notnull
{
    public List<IEventHandler<TEvent>> Handlers { get; } = new();
}

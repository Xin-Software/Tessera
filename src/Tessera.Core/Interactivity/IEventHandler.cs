namespace Tessera.Core.Interactivity;

public interface IEventHandler<in TEvent>
    where TEvent : notnull
{
    ValueTask<EventResult> HandleEventAsync(TEvent ev, CancellationToken cancellationToken = default);
}
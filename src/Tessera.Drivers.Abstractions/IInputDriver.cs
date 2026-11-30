using Tessera.Core.Interactivity;

namespace Tessera.Drivers.Abstractions;

public interface IInputDriver : IAsyncDisposable
{
    /// <summary>
    /// Begin pumping input events into the provided queue. Should return when cancellation is requested.
    /// </summary>
	ValueTask RunAsync(IInputEventSink sink, CancellationToken cancellationToken = default);
}

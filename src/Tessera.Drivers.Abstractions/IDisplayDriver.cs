using Tessera.Core.Surface;
using Tessera.Core.Presentation;

namespace Tessera.Drivers.Abstractions;

public interface IDisplayDriver : IFramePresenter, IAsyncDisposable
{
    ValueTask InitializeAsync(CancellationToken cancellationToken = default);

    // `Render` naming feels more natural for a driver
    ValueTask RenderAsync(CellBuffer buffer, CancellationToken cancellationToken = default);
	ValueTask IFramePresenter.PresentAsync(CellBuffer buffer, CancellationToken cancellationToken)
		=> RenderAsync(buffer, cancellationToken);
}

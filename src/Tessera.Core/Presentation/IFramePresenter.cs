using Tessera.Core.Surface;

namespace Tessera.Core.Presentation;

public interface IFramePresenter
{
	(int Width, int Height) GetDisplaySize();
	ValueTask PresentAsync(CellBuffer buffer, CancellationToken cancellationToken = default);
}

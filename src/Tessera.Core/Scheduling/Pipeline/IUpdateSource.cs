namespace Tessera.Core.Scheduling.Pipeline;

public interface IUpdateSource
{
	/// <summary>
	/// Updates application/scene state for the frame.
	/// Return <c>true</c> if this source expects to run again next frame (i.e. it is animating / has pending work).
	/// </summary>
	ValueTask<bool> UpdateAsync(UpdateContext context, CancellationToken cancellationToken = default);
}

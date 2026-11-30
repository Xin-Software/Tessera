namespace Tessera.Core.Scheduling;

/// <summary>
/// Narrow surface for waking a <see cref="FrameLoop"/> from external sources.
/// </summary>
public interface IFrameWakeSink
{
	void Wake();
}

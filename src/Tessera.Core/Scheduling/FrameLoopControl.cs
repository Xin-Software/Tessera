using System.Threading.Channels;

namespace Tessera.Core.Scheduling;

public sealed class FrameLoopControl : IFrameWakeSink
{
    private readonly ChannelWriter<bool> _wakeWriter;
    private int _continuous;

    internal FrameLoopControl(ChannelWriter<bool> wakeWriter)
    {
        _wakeWriter = wakeWriter ?? throw new ArgumentNullException(nameof(wakeWriter));
    }

    public bool IsContinuous => Volatile.Read(ref _continuous) != 0;

    public void Wake()
    {
        _wakeWriter.TryWrite(true);
    }

    public void SetContinuous(bool enabled)
    {
        Interlocked.Exchange(ref _continuous, enabled ? 1 : 0);
        Wake();
    }
}

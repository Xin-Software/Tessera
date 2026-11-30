using Tessera.Core;

namespace Tessera.Core.Scheduling;

public readonly record struct FrameLoopDecision(
    Optional<bool> Continuous,
    bool Wake,
    bool StopRequested)
{
    public static FrameLoopDecision None => default;

    public static FrameLoopDecision Stop() => new(Optional<bool>.Unset, Wake: false, StopRequested: true);

    public static FrameLoopDecision RequestWake() => new(Optional<bool>.Unset, Wake: true, StopRequested: false);

    public static FrameLoopDecision SetContinuous(bool enabled)
        => new(Optional<bool>.From(enabled), Wake: false, StopRequested: false);

    public FrameLoopDecision WithWake(bool wake = true) => this with { Wake = wake };
}

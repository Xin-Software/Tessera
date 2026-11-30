namespace Tessera.Core.Scheduling;

public sealed record FrameLoopOptions
{
    public FrameLoopMode Mode { get; init; } = FrameLoopMode.EventDriven;

    /// <summary>
    /// Optional diagnostics hook. FrameLoop does not log directly; hosts can route warnings to any sink.
    /// </summary>
    public Diagnostics.IDiagnosticSink? DiagnosticSink { get; init; }

    /// <summary>
    /// Target time per frame when a timer is active (FixedRate, Hybrid continuous).
    /// </summary>
    public TimeSpan? TargetFrameTime { get; init; }

    /// <summary>
    /// Optional clamp for DeltaTime to avoid huge jumps after pauses/debugging.
    /// </summary>
    public TimeSpan? MaxDeltaTime { get; init; }

    /// <summary>
    /// When true and a timer is active, DeltaTime is reported as TargetFrameTime (rather than wall-clock).
    /// </summary>
    public bool UseFixedDeltaTime { get; init; }

    public static FrameLoopOptions EventDriven() => new()
    {
        Mode = FrameLoopMode.EventDriven
    };

    public static FrameLoopOptions FixedRate(TimeSpan targetFrameTime) => new()
    {
        Mode = FrameLoopMode.FixedRate,
        TargetFrameTime = targetFrameTime
    };

    public static FrameLoopOptions FixedRate(double fps) => FixedRate(FromFps(fps));

    public static FrameLoopOptions Hybrid(TimeSpan targetFrameTime) => new()
    {
        Mode = FrameLoopMode.Hybrid,
        TargetFrameTime = targetFrameTime
    };

    public static FrameLoopOptions Hybrid(double fps) => Hybrid(FromFps(fps));

    private static TimeSpan FromFps(double fps) => TimeSpan.FromSeconds(1.0 / Math.Max(1e-9, fps));
}

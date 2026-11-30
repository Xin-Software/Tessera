namespace Tessera.Core.Scheduling;

public readonly record struct FrameTime(
    long FrameIndex,
    TimeSpan TotalTime,
    TimeSpan DeltaTime);

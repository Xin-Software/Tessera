using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Pipeline;
using Xunit;

namespace Tessera.Core.Tests.Scheduling;

public sealed class FrameLoopTests
{
    [Fact]
    public async Task EventDriven_RunsOnlyWhenWoken()
    {
        var loop = new FrameLoop(FrameLoopOptions.EventDriven());

        var frames = 0;
        var secondFrame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var pipeline = new DelegatingPipeline((ctx, ct) =>
            {
                var n = Interlocked.Increment(ref frames);
                if (n == 2)
                    secondFrame.TrySetResult();

                return ValueTask.FromResult(n >= 2 ? FrameLoopDecision.Stop() : FrameLoopDecision.None);
            });

        var runTask = loop.RunAsync(pipeline, cts.Token);

        await Task.Delay(50, CancellationToken.None);
        Assert.Equal(1, Volatile.Read(ref frames));

        loop.Control.Wake();

        await secondFrame.Task.WaitAsync(TimeSpan.FromSeconds(1));
        await runTask;
    }

    [Fact]
    public async Task FixedRate_WakeCanPreemptTimer()
    {
        var loop = new FrameLoop(FrameLoopOptions.FixedRate(TimeSpan.FromSeconds(1)));

        var frames = 0;
        var secondFrame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var pipeline = new DelegatingPipeline((ctx, ct) =>
            {
                var n = Interlocked.Increment(ref frames);
                if (n == 2)
                    secondFrame.TrySetResult();

                return ValueTask.FromResult(n >= 2 ? FrameLoopDecision.Stop() : FrameLoopDecision.None);
            });

        var runTask = loop.RunAsync(pipeline, cts.Token);

        await Task.Delay(50, CancellationToken.None);
        Assert.Equal(1, Volatile.Read(ref frames));

        loop.Control.Wake();

        await secondFrame.Task.WaitAsync(TimeSpan.FromSeconds(1));
        await runTask;
    }

    [Fact]
    public async Task Hybrid_ContinuousControlsTimer()
    {
        var loop = new FrameLoop(FrameLoopOptions.Hybrid(TimeSpan.FromMilliseconds(20)));

        var frames = 0;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var pipeline = new DelegatingPipeline((ctx, ct) =>
            {
                var n = Interlocked.Increment(ref frames);

                if (n == 1)
                    return ValueTask.FromResult(FrameLoopDecision.SetContinuous(true));

                if (n >= 4)
                    return ValueTask.FromResult(FrameLoopDecision.Stop());

                return ValueTask.FromResult(FrameLoopDecision.None);
            });

        var runTask = loop.RunAsync(pipeline, cts.Token);

        await runTask;
        Assert.True(Volatile.Read(ref frames) >= 4);
    }

    [Fact]
    public async Task StopRequested_StopsWithoutCancellation()
    {
        var loop = new FrameLoop(FrameLoopOptions.EventDriven());

        var frames = 0;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var pipeline = new DelegatingPipeline((ctx, ct) =>
            {
                var n = Interlocked.Increment(ref frames);
                return ValueTask.FromResult(n >= 1 ? FrameLoopDecision.Stop() : FrameLoopDecision.None);
            });

        var runTask = loop.RunAsync(pipeline, cts.Token);

        await runTask;
        Assert.Equal(1, Volatile.Read(ref frames));
    }

    private sealed class DelegatingPipeline : IFramePipeline
    {
        private readonly Func<FrameLoopContext, CancellationToken, ValueTask<FrameLoopDecision>> _execute;

        public DelegatingPipeline(Func<FrameLoopContext, CancellationToken, ValueTask<FrameLoopDecision>> execute)
            => _execute = execute ?? throw new ArgumentNullException(nameof(execute));

        public ValueTask<FrameLoopDecision> ExecuteAsync(FrameLoopContext ctx, CancellationToken cancellationToken = default)
            => _execute(ctx, cancellationToken);
    }
}

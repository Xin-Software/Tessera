using System.Diagnostics;
using System.Threading.Channels;
using Tessera.Core;
using Tessera.Core.Diagnostics;
using Tessera.Core.Scheduling.Pipeline;

namespace Tessera.Core.Scheduling;

public sealed class FrameLoop
{
    private readonly FrameLoopOptions _options;
    private readonly Channel<bool> _wake;
	private readonly FrameLoopControl _control;

	public IFrameWakeSink Control => _control;

    public FrameLoop(FrameLoopOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        if (_options.Mode != FrameLoopMode.EventDriven && _options.TargetFrameTime is null)
        {
            throw new ArgumentException(
                $"{nameof(FrameLoopOptions.TargetFrameTime)} must be set for {_options.Mode}.",
                nameof(options));
        }

        _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropOldest
        });

		_control = new FrameLoopControl(_wake.Writer);
    }

    public Task RunAsync(IFramePipeline pipeline, CancellationToken cancellationToken = default)
    {
        if (pipeline is null)
            throw new ArgumentNullException(nameof(pipeline));

        return RunCoreAsync(pipeline.ExecuteAsync, cancellationToken);
    }

    private async Task RunCoreAsync(
        Func<FrameLoopContext, CancellationToken, ValueTask<FrameLoopDecision>> onFrame,
        CancellationToken cancellationToken)
    {
        if (onFrame is null)
            throw new ArgumentNullException(nameof(onFrame));

        var stopwatch = Stopwatch.StartNew();
        // TODO: Switch to more efficient time measurement?
        //var startTime = Stopwatch.GetTimestamp();

        var frameIndex = 0L;
        var lastTime = TimeSpan.Zero;

        var interval = _options.TargetFrameTime ?? TimeSpan.Zero;
        var nextTick = interval;

        var diagnostics = _options.DiagnosticSink;
        if (diagnostics is not null)
        {
            var record = DiagnosticRecord.Create<FrameLoop>(
                DiagnosticSeverity.Information,
                $"Starting. Mode={_options.Mode} TargetFrameTime={_options.TargetFrameTime?.TotalMilliseconds:0.##}ms UseFixedDelta={_options.UseFixedDeltaTime} MaxDelta={_options.MaxDeltaTime?.TotalMilliseconds:0.##}ms");

            diagnostics.Report(in record);
        }

        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var budgetEnabled = _options.Mode == FrameLoopMode.FixedRate
					|| (_options.Mode == FrameLoopMode.Hybrid && _control.IsContinuous);

                FrameWakeReason wakeReason;
                if (frameIndex == 0)
                {
                    wakeReason = FrameWakeReason.Initial;
                }
                else
                {
                    (wakeReason, nextTick) = await WaitForNextFrameAsync(stopwatch, interval, nextTick, cancellationToken).ConfigureAwait(false);
                }

                var now = stopwatch.Elapsed;

                var delta = frameIndex == 0 ? TimeSpan.Zero : now - lastTime;
                lastTime = now;

                if (_options.UseFixedDeltaTime && wakeReason == FrameWakeReason.Timer && interval > TimeSpan.Zero)
                    delta = interval;

                if (_options.MaxDeltaTime is { } maxDelta && delta > maxDelta)
                    delta = maxDelta;

                var time = new FrameTime(frameIndex, now, delta);

                if (diagnostics is not null)
                {
                    var record = DiagnosticRecord.Create<FrameLoop>(
                        DiagnosticSeverity.Trace,
                        $"FrameStart Frame={time.FrameIndex} Wake={wakeReason} Now={time.TotalTime.TotalMilliseconds:0.##}ms Delta={time.DeltaTime.TotalMilliseconds:0.##}ms Continuous={_control.IsContinuous}");

                    diagnostics.Report(in record);
                }

                var workStart = stopwatch.Elapsed;
				var decision = await onFrame(new FrameLoopContext(time, wakeReason, _control), cancellationToken).ConfigureAwait(false);
                var workTime = stopwatch.Elapsed - workStart;

                if (diagnostics is not null)
                {
                    var record = DiagnosticRecord.Create<FrameLoop>(
                        DiagnosticSeverity.Trace,
                        $"FrameEnd Frame={time.FrameIndex} WorkTime={workTime.TotalMilliseconds:0.##}ms Stop={decision.StopRequested} Continuous={(decision.Continuous.HasValue ? decision.Continuous.Value.ToString() : "(unchanged)")} Wake={decision.Wake}");

                    diagnostics.Report(in record);
                }

                if (budgetEnabled && _options.TargetFrameTime is { } budget && budget > TimeSpan.Zero && workTime > budget)
                {
				var record = DiagnosticRecord.Create<FrameLoop>(
					DiagnosticSeverity.Warning,
					$"Frame over budget. WorkTime={workTime.TotalMilliseconds:0.##}ms Budget={budget.TotalMilliseconds:0.##}ms Frame={time.FrameIndex}");

				_options.DiagnosticSink?.Report(in record);
                }

                if (decision.StopRequested)
                    break;

                var continuousChanged = false;
                if (decision.Continuous.HasValue)
                {
                    var desired = decision.Continuous.Value;
					if (_control.IsContinuous != desired)
                    {
						_control.SetContinuous(desired);
                        continuousChanged = true;
                    }
                }

                if (decision.Wake && !continuousChanged)
					_control.Wake();

                frameIndex++;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Expected shutdown path.
            if (diagnostics is not null)
            {
                var record = DiagnosticRecord.Create<FrameLoop>(
                    DiagnosticSeverity.Information,
                    "Cancelled.");
                diagnostics.Report(in record);
            }
        }
        finally
        {
            if (diagnostics is not null)
            {
                var record = DiagnosticRecord.Create<FrameLoop>(
                    DiagnosticSeverity.Information,
                    "Stopped.");
                diagnostics.Report(in record);
            }
        }
    }

    private async ValueTask<(FrameWakeReason WakeReason, TimeSpan NextTick)> WaitForNextFrameAsync(
        Stopwatch stopwatch,
        TimeSpan interval,
        TimeSpan nextTick,
        CancellationToken cancellationToken)
    {
        var timerEnabled = _options.Mode switch
        {
            FrameLoopMode.EventDriven => false,
            FrameLoopMode.FixedRate => true,
			FrameLoopMode.Hybrid => _control.IsContinuous,
            _ => throw new InvalidOperationException($"Unsupported mode: {_options.Mode}")
        };

        if (!timerEnabled)
        {
            await _wake.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            return (FrameWakeReason.Wake, nextTick);
        }

        var now = stopwatch.Elapsed;
        var delay = nextTick - now;
        if (delay < TimeSpan.Zero)
            delay = TimeSpan.Zero;

        var wakeTask = _wake.Reader.ReadAsync(cancellationToken).AsTask();
        var delayTask = Task.Delay(delay, cancellationToken);

        var completed = await Task.WhenAny(wakeTask, delayTask).ConfigureAwait(false);
        if (completed == wakeTask)
        {
            await wakeTask.ConfigureAwait(false);
            return (FrameWakeReason.Wake, nextTick);
        }

        nextTick = AdvanceTick(nextTick, interval, stopwatch.Elapsed);
        return (FrameWakeReason.Timer, nextTick);
    }

    private static TimeSpan AdvanceTick(TimeSpan nextTick, TimeSpan interval, TimeSpan now)
    {
        if (interval <= TimeSpan.Zero)
            return now;

        nextTick += interval;
        while (nextTick <= now)
            nextTick += interval;

        return nextTick;
    }
}

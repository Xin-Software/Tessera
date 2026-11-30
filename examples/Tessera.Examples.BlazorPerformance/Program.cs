using System.Diagnostics;
using System.Globalization;
using Tessera.Blazor;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Examples.BlazorPerformance;

const int warmupIterations = 30;
const int defaultIterations = 120;
const int width = 120;
const int height = 40;
const double frameBudgetMs = 1000.0 / 60;
const string usage = "Usage: Tessera.Examples.BlazorPerformance [all|mount|paint|dispatch|input] [iterations]";

if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(usage);
    return 0;
}

(string Name, bool ReportsFrameRate)[] workloads =
[
    ("mount", false),
    ("paint", true),
    ("dispatch", false),
    ("input", true)
];
var selection = args.Length == 0 ? "all" : args[0];
var iterations = defaultIterations;
if (args.Length > 2 ||
    (selection != "all" && !workloads.Any(workload => workload.Name == selection)) ||
    (args.Length == 2 && (!int.TryParse(args[1], out iterations) || iterations is < 1 or > 100_000)))
{
    Console.Error.WriteLine(usage);
    Console.Error.WriteLine("Use an iteration count from 1 to 100,000.");
    return 2;
}

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
await VerifyFixtureAsync();
Console.WriteLine($".NET {Environment.Version} | {width}x{height} cells | {warmupIterations} warmup iterations | {iterations} measured iterations");
Console.WriteLine();

foreach (var (name, reportsFrameRate) in workloads)
{
    if (selection != "all" && selection != name)
        continue;

    await using var session = name == "mount" ? null : await OpenAsync();
    CellBuffer? lastInputFrame = null;
    Func<ValueTask> run = name switch
    {
        "mount" => MountAndPaintAsync,
        "paint" => async () => { await session!.RenderAsync(); },
        "dispatch" => async () => { await AdvanceAsync(session!); },
        "input" => async () => { lastInputFrame = await AdvanceAndPaintAsync(session!); },
        _ => throw new InvalidOperationException($"Unknown workload {name}.")
    };

    for (var i = 0; i < warmupIterations; i++)
        await run();

    var elapsedMs = new double[iterations];
    var overBudget = 0;
    var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
    for (var i = 0; i < iterations; i++)
    {
        var start = Stopwatch.GetTimestamp();
        await run();
        var duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        elapsedMs[i] = duration;
        if (reportsFrameRate && duration > frameBudgetMs)
            overBudget++;
    }
    var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;

    if (session is not null)
    {
        var expectedTick = name == "paint" ? 0 : warmupIterations + iterations;
        VerifyFrame(lastInputFrame ?? await session.RenderAsync(), expectedTick);
    }

    var throughput = iterations * 1000 / elapsedMs.Sum();
    Array.Sort(elapsedMs);
    Console.WriteLine($"{name} | p50 {Percentile(elapsedMs, 0.50):F3} ms | p95 {Percentile(elapsedMs, 0.95):F3} ms | p99 {Percentile(elapsedMs, 0.99):F3} ms | {(double)allocated / iterations:F0} B/op");
    if (reportsFrameRate)
        Console.WriteLine($"  {throughput:F1} uncapped frames/s | {overBudget}/{iterations} frames over {frameBudgetMs:F2} ms");
    else
        Console.WriteLine($"  {throughput:F1} ops/s");
}

return 0;

static Task<TesseraBlazorSession> OpenAsync() => TesseraBlazorSession.OpenAsync<StressBoard>(width, height);

static async ValueTask MountAndPaintAsync()
{
    await using var session = await OpenAsync();
    await session.RenderAsync();
}

static async ValueTask AdvanceAsync(TesseraBlazorSession session)
{
    if (!await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Enter, '\r', 0)))
        throw new InvalidOperationException("The benchmark button did not consume Enter.");
}

static async ValueTask<CellBuffer> AdvanceAndPaintAsync(TesseraBlazorSession session)
{
    await AdvanceAsync(session);
    return await session.RenderIfDueAsync()
        ?? throw new InvalidOperationException("The benchmark button did not invalidate the frame.");
}

static async Task VerifyFixtureAsync()
{
    await using var session = await OpenAsync();
    VerifyFrame(await session.RenderAsync(), 0);
    VerifyFrame(await AdvanceAndPaintAsync(session), 1);
}

static void VerifyFrame(CellBuffer frame, int tick)
{
    var screen = frame.ToString();
    if (frame.Width != width || frame.Height != height ||
        !screen.Contains($"Tick {tick} ", StringComparison.Ordinal) ||
        !screen.Split('\n').Any(line => line.Contains("Channel 0 ", StringComparison.Ordinal) &&
            line.Contains($"Reading {tick % 100} ", StringComparison.Ordinal)))
    {
        throw new InvalidOperationException($"The benchmark frame did not show tick {tick} and its updated reading.");
    }
}

static double Percentile(double[] sortedSamples, double percentile)
    => sortedSamples[(int)Math.Ceiling(sortedSamples.Length * percentile) - 1];

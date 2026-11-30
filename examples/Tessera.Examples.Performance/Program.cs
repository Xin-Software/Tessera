using System.Diagnostics;
using System.Globalization;
using Tessera.Examples.Performance;

const int warmupIterations = 30;
const int defaultIterations = 120;
const double frameBudgetMs = 1000.0 / 60;
const string usage = "Usage: Tessera.Examples.Performance [all|full|dirty|layout|invalidation] [iterations]";

if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(usage);
    return 0;
}

(string Name, Func<Func<int, ValueTask>> Create, bool IsRender)[] workloads =
[
    ("full", () => Workloads.Render(partial: false), true),
    ("dirty", () => Workloads.Render(partial: true), true),
    ("layout", Workloads.Layout, false),
    ("invalidation", Workloads.Invalidation, false)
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
Console.WriteLine($".NET {Environment.Version} | {warmupIterations} warmup iterations | {iterations} measured iterations");
Console.WriteLine();

foreach (var (name, create, isRender) in workloads)
{
    if (selection != "all" && selection != name)
        continue;

    var run = create();

    for (var i = 0; i < warmupIterations; i++)
        await run(i);

    var elapsedMs = new double[iterations];
    var overBudget = 0;
    var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
    for (var i = 0; i < iterations; i++)
    {
        var start = Stopwatch.GetTimestamp();
        await run(warmupIterations + i);
        var duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        elapsedMs[i] = duration;
        if (duration > frameBudgetMs)
            overBudget++;
    }
    var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;

    var throughput = iterations * 1000 / elapsedMs.Sum();
    Array.Sort(elapsedMs);
    Console.WriteLine($"{name} | p50 {Percentile(elapsedMs, 0.50):F3} ms | p95 {Percentile(elapsedMs, 0.95):F3} ms | p99 {Percentile(elapsedMs, 0.99):F3} ms | {(double)allocated / iterations:F0} B/op");
    if (isRender)
        Console.WriteLine($"  {throughput:F1} uncapped frames/s | {overBudget}/{iterations} frames over {frameBudgetMs:F2} ms");
    else
        Console.WriteLine($"  {throughput:F1} ops/s");
}

return 0;

static double Percentile(double[] sortedSamples, double percentile)
    => sortedSamples[(int)Math.Ceiling(sortedSamples.Length * percentile) - 1];

# Tessera performance example

Run all four workloads from the repository root with the .NET 10 SDK.

```sh
dotnet run -c Release --project examples/Tessera.Examples.Performance
```

Run one workload with a specific number of measured iterations.

```sh
dotnet run -c Release --project examples/Tessera.Examples.Performance -- dirty 1000
```

| Workload | Work per iteration |
| --- | --- |
| `full` | Redraw a 240×80 surface with 160 tiles, five z-layers, and a marker that changes color. |
| `dirty` | Redraw the same scene after changing one cell. |
| `layout` | Arrange 24 nested linear containers around a wrapping row of 64 leaves. Alternate between 225 and 240 columns. |
| `invalidation` | Enqueue and drain 400 layout invalidations for sibling nodes. |

Each workload runs 30 warmup iterations and measures 120 iterations by default. Setup and console output occur outside measurement. The render workloads use the Core render stage and include composition into the persistent buffer.

Use **p95 milliseconds** and **bytes per operation** to compare builds. The p95 is the time within which 95% of iterations finish. Allocation counts cover the process during each sample run. The example also reports median and p99 latency.

Uncapped frames per second describe Core render throughput. The example excludes frame pacing and terminal output. The count above 16.67 ms shows how often rendering alone exceeds a 60 FPS budget. Use 1,000 or more iterations when comparing p99 results.

Compare runs on the same machine with the same workload and iteration count. Run without a debugger and repeat each measurement. For an application that uses `FrameLoop`, set `FrameLoopOptions.DiagnosticSink` to observe `FrameEnd` work time. That measure includes pipeline work and any presentation it awaits.

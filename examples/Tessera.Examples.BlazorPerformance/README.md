# Tessera.Blazor performance example

Run the headless benchmark from the repository root with the .NET 10 SDK.

```sh
dotnet run -c Release --project examples/Tessera.Examples.BlazorPerformance
dotnet run -c Release --project examples/Tessera.Examples.BlazorPerformance -- input 1000
```

The fixture uses a 120×40-cell viewport and a board with 80 keyed Razor row components.
Pressing Enter increments a counter and changes the reading in every row.
The benchmark checks the counter and the first row's reading outside the measurement.

| Workload | Work per iteration |
| --- | --- |
| `mount` | Open a new session, mount the board, paint the first frame, and dispose of the session. |
| `paint` | Force a viewport paint with an existing session and an unchanged document. |
| `dispatch` | Send Enter through the focused button, update Razor components, and apply the Blazor batch to the DOM. |
| `input` | Run the same dispatch and paint the resulting frame with `RenderIfDueAsync`. |

Each workload runs 30 warmup iterations and measures 120 iterations by default.
The benchmark reports p50, p95, and p99 latency with process-wide allocated bytes per operation.
Use p95 and bytes per operation to compare builds.

The frame rate for `paint` and `input` measures headless throughput without pacing or terminal output.
The 16.67 ms threshold shows how often each exceeds a 60 FPS budget.
The `mount` and `dispatch` workloads report operations per second.

Use the same machine, runtime, workload, and iteration count for comparisons.
Run at least three trials with 1,000 measured iterations per workload for p99 comparisons.
Record results and library commits in the [performance history](../../PERFORMANCE.md).

# Tessera performance history

This file records measurements for exact commits. Append new measurements and keep the earlier results.

## Core measurement procedure

Build the recorded commit in a clean checkout with the Release configuration. Run the [performance example](examples/Tessera.Examples.Performance/README.md) three times with 1,000 measured iterations per workload.

```sh
dotnet build examples/Tessera.Examples.Performance/Tessera.Examples.Performance.csproj -c Release
for trial in 1 2 3; do
  dotnet run -c Release --no-build --project examples/Tessera.Examples.Performance -- all 1000
done
```

Each run includes 30 warmup iterations per workload. Report the median of the three runs for each latency percentile, allocation figure, and throughput figure. Sum the render iterations over 16.67 ms across all three runs.

Keep the machine, runtime, and workload definitions fixed when comparing commits. Record changes to the environment or workload. Render throughput excludes frame pacing and terminal output.

## Core performance branch merge

Both commits used an Intel Core i5-8400 on Linux 7.3.4-300.fc45.x86_64 with .NET SDK 10.0.113.

### Before the merge

Commit `40496b558e69d6a74b5a3f8589ee7f59c00183e3`.
Measured at 2026-11-29T12:12:43Z with .NET runtime 10.0.13.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `full` | 4.271 | 4.812 | 5.171 | 3,859,672 | 231.0 frames/s | 0/3,000 |
| `dirty` | 2.992 | 3.324 | 3.565 | 2,768,522 | 336.5 frames/s | 0/3,000 |
| `layout` | 0.792 | 2.490 | 2.845 | 118,362 | 1,066.8 ops/s | — |
| `invalidation` | 1.886 | 1.939 | 1.968 | 35,184 | 527.3 ops/s | — |

### After the merge

Commit `370c392b8ac55dca00e055a427607cee16f49af4`.
Measured at 2026-11-29T12:54:27Z with .NET runtime 10.0.13.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `full` | 3.370 | 4.328 | 5.019 | 2,940,048 | 294.5 frames/s | 0/3,000 |
| `dirty` | 0.013 | 0.019 | 0.023 | 3,064 | 69,562.3 frames/s | 0/3,000 |
| `layout` | 0.291 | 0.636 | 0.752 | 91,447 | 2,728.5 ops/s | — |
| `invalidation` | 0.133 | 0.157 | 0.184 | 22,480 | 7,309.5 ops/s | — |

## Blazor measurement procedure

Build the recorded library commit in a clean checkout with the Release configuration.
For older commits, copy the source files from the [Blazor performance example](examples/Tessera.Examples.BlazorPerformance/README.md).
Use the same version of the example for each commit in a comparison.

```sh
dotnet build examples/Tessera.Examples.BlazorPerformance/Tessera.Examples.BlazorPerformance.csproj -c Release
for trial in 1 2 3; do
  dotnet run -c Release --no-build --project examples/Tessera.Examples.BlazorPerformance -- all 1000
done
```

Use the same method as Core to summarize three trials and count missed frame budgets.
Blazor measures a 120×40-cell viewport with 80 keyed Razor components.
Rates for `paint` and `input` exclude frame pacing and terminal output.

## Blazor baseline across the Core merge

Both builds used the benchmark from commit `49fad0251e2bd47e4966d986bcde844e913965c4`.
The runs alternated between the library commits below.
The machine used an Intel Core i5-8400 on Linux 7.3.4-300.fc45.x86_64, .NET SDK 10.0.113, and .NET runtime 10.0.13.
These trials measure how the Core merge affects workloads that use the Blazor session.
The six trials ran from 2026-11-29T13:54:00Z to 2026-11-29T14:06:07Z.

### Before the Core merge

Library commit `40496b558e69d6a74b5a3f8589ee7f59c00183e3`.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `mount` | 44.819 | 46.505 | 48.891 | 19,492,207 | 22.4 ops/s | — |
| `paint` | 34.035 | 37.254 | 38.308 | 12,522,983 | 29.0 frames/s | 3,000/3,000 |
| `dispatch` | 0.475 | 0.572 | 0.993 | 156,405 | 1,978.2 ops/s | — |
| `input` | 34.664 | 38.606 | 39.462 | 12,687,735 | 28.2 frames/s | 3,000/3,000 |

### After the Core merge

Library commit `370c392b8ac55dca00e055a427607cee16f49af4`.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `mount` | 44.497 | 46.853 | 48.765 | 19,493,927 | 22.7 ops/s | — |
| `paint` | 33.324 | 36.580 | 38.036 | 12,525,519 | 29.6 frames/s | 3,000/3,000 |
| `dispatch` | 0.495 | 0.900 | 1.095 | 156,396 | 1,876.2 ops/s | — |
| `input` | 33.803 | 37.645 | 38.575 | 12,690,303 | 28.8 frames/s | 3,000/3,000 |

### Dispatch in separate processes

We repeated the comparison with `dispatch 1000` to check the dispatch timing from the combined trials.
Each commit ran three trials with the same harness and environment.

| Library commit | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate |
| --- | ---: | ---: | ---: | ---: | ---: |
| `40496b5` | 0.694 | 2.246 | 2.587 | 158,800 | 950.8 ops/s |
| `370c392` | 0.738 | 2.165 | 2.585 | 159,257 | 959.4 ops/s |

The p95 increase from the combined trials did not reproduce in the separate dispatch trials.

## HTML, CSS, and Blazor performance integration

### Candidate checks

The paired candidate trials isolated each change before integration.
The final comparison uses the unchanged 80-component board.

| Candidate | Focused result | Decision |
| --- | --- | --- |
| Read gaps only for flex and grid | Board paint p95 fell from 36.408 to 35.508 ms. Allocations fell from 12,525,428 to 12,334,439 B/op. | Retained |
| Defer unused box property reads | Inline-rich HTML paint p95 fell from 45.626 to 31.388 ms. Allocations fell from 9,045,188 to 6,977,036 B/op. | Retained |
| Reuse converted styles | Board paint p95 fell from 35.886 to 20.306 ms. Input p95 fell from 35.754 to 23.659 ms. Paint allocations fell from 11,984,484 to 8,358,632 B/op. Input allocations fell from 12,148,199 to 8,521,942 B/op. | Retained |
| Reuse paragraph line breaks | Wrapped HTML viewport p95 fell from 12.295 to 10.683 ms. Allocations fell from 2,366,978 to 2,334,676 B/op. | Retained |
| Skip unrelated image refreshes | For 100 text-only updates, refreshes fell from 100 to zero. Dispatch p95 fell from 0.937 to 0.918 ms. Allocations fell from 71,818 to 70,324 B/op. | Retained |
| Parse common CSS lengths and colors directly | Length p95 fell from 221.9 to 76.2 ns/op, and allocations fell from 215.3 to 0 B/op. Color p95 fell from 668.1 to 556.0 ns/op, and allocations fell from 788.4 to 477.8 B/op. | Retained |

The style cache reuses conversion results after the first paint. The renderer resolves the live cascade before each lookup.
Each entry records declarations, inherited colors and text style, whether the caller forces a layout box, and culture.
The renderer applies current animation values, focus, and HTML hints after each lookup.
The cache holds up to 1,024 weak entries per session and recovers space after collection.
The renderer converts the style again when inputs change, declarations are large or use shorthand, or culture is mutable.

Blazor skips source checks for proven text edits. Other structural edits still check image sources.
A focus handler that changes a source during paint can defer the new image to the next frame.

The parser probe measured the p95 of batches with tiered compilation disabled. Each batch uses the same set of representative values.
With default tiering, mixed color p95 improved, but median costs increased in the short probe.
The final board comparison uses default tiering.

### Combined benchmark

Both builds used benchmark commit `49fad0251e2bd47e4966d986bcde844e913965c4`.
Both used an Intel Core i5-8400 with Linux 7.3.4-300.fc45.x86_64.
The .NET SDK was 10.0.113. The runtime was 10.0.13.
The first trial started at 2026-11-29T16:35:08Z.
The last trial started at 2026-11-29T16:44:28Z.
The paired Release trials alternated between the baseline and integration builds.

#### Baseline

The baseline used library commit `cf42bbf235fa5d7ea14b933f60583ab5f058b5fb`.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `mount` | 45.583 | 50.721 | 67.931 | 19,494,459 | 21.4 ops/s | — |
| `paint` | 34.894 | 39.652 | 66.467 | 12,525,503 | 27.7 frames/s | 3,000/3,000 |
| `dispatch` | 0.487 | 0.646 | 1.460 | 156,401 | 1,850.6 ops/s | — |
| `input` | 35.559 | 45.388 | 60.222 | 12,690,275 | 26.3 frames/s | 3,000/3,000 |

#### Integration build

The integration build used library commit `29be18551de2e2a28db9118692c7d233700d0269`.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `mount` | 44.712 | 49.141 | 56.270 | 18,950,013 | 22.2 ops/s | — |
| `paint` | 17.156 | 20.408 | 21.613 | 8,354,380 | 56.1 frames/s | 2,272/3,000 |
| `dispatch` | 0.450 | 0.544 | 1.041 | 156,210 | 2,096.3 ops/s | — |
| `input` | 18.279 | 21.939 | 22.985 | 8,519,099 | 52.6 frames/s | 2,715/3,000 |

#### Standalone dispatch

Each commit ran three additional dispatch trials in separate processes. Each trial measured 1,000 updates.

| Library commit | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate |
| --- | ---: | ---: | ---: | ---: | ---: |
| `cf42bbf` | 0.717 | 2.608 | 3.007 | 158,857 | 888.9 ops/s |
| `29be185` | 0.732 | 2.225 | 3.018 | 158,740 | 957.1 ops/s |

<details>
<summary>Individual trials</summary>

| Build | Trial | Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Baseline | 1 | `mount` | 47.059 | 55.376 | 67.931 | 19,495,378 | 21.0 ops/s | — |
| Baseline | 1 | `paint` | 34.894 | 39.284 | 43.328 | 12,525,450 | 28.2 frames/s | 1,000/1,000 |
| Baseline | 1 | `dispatch` | 0.509 | 0.646 | 1.321 | 156,408 | 1,844.5 ops/s | — |
| Baseline | 1 | `input` | 35.431 | 39.676 | 42.047 | 12,690,354 | 27.7 frames/s | 1,000/1,000 |
| Baseline | 2 | `mount` | 44.850 | 47.992 | 50.557 | 19,494,459 | 22.5 ops/s | — |
| Baseline | 2 | `paint` | 33.724 | 41.207 | 95.812 | 12,525,503 | 27.6 frames/s | 1,000/1,000 |
| Baseline | 2 | `dispatch` | 0.487 | 0.588 | 1.460 | 156,401 | 1,891.3 ops/s | — |
| Baseline | 2 | `input` | 35.559 | 45.388 | 88.618 | 12,690,275 | 26.3 frames/s | 1,000/1,000 |
| Baseline | 3 | `mount` | 45.583 | 50.721 | 97.566 | 19,493,698 | 21.4 ops/s | — |
| Baseline | 3 | `paint` | 35.029 | 39.652 | 66.467 | 12,525,517 | 27.7 frames/s | 1,000/1,000 |
| Baseline | 3 | `dispatch` | 0.484 | 0.985 | 1.505 | 156,399 | 1,850.6 ops/s | — |
| Baseline | 3 | `input` | 38.807 | 51.718 | 60.222 | 12,690,222 | 24.7 frames/s | 1,000/1,000 |
| Integration | 1 | `mount` | 44.712 | 49.141 | 56.270 | 18,950,013 | 22.2 ops/s | — |
| Integration | 1 | `paint` | 17.148 | 20.233 | 21.613 | 8,354,381 | 56.4 frames/s | 605/1,000 |
| Integration | 1 | `dispatch` | 0.450 | 0.544 | 1.376 | 156,210 | 2,096.3 ops/s | — |
| Integration | 1 | `input` | 17.397 | 20.997 | 21.810 | 8,519,099 | 55.2 frames/s | 805/1,000 |
| Integration | 2 | `mount` | 44.368 | 48.115 | 51.745 | 18,948,636 | 22.7 ops/s | — |
| Integration | 2 | `paint` | 17.156 | 20.408 | 21.607 | 8,354,380 | 56.1 frames/s | 678/1,000 |
| Integration | 2 | `dispatch` | 0.443 | 0.519 | 0.936 | 156,217 | 2,187.5 ops/s | — |
| Integration | 2 | `input` | 19.199 | 41.777 | 62.168 | 8,519,048 | 44.6 frames/s | 921/1,000 |
| Integration | 3 | `mount` | 50.073 | 57.728 | 65.717 | 18,953,155 | 19.8 ops/s | — |
| Integration | 3 | `paint` | 18.825 | 23.349 | 25.065 | 8,354,374 | 51.2 frames/s | 989/1,000 |
| Integration | 3 | `dispatch` | 0.476 | 0.596 | 1.041 | 156,181 | 2,030.5 ops/s | — |
| Integration | 3 | `input` | 18.279 | 21.939 | 22.985 | 8,519,115 | 52.6 frames/s | 989/1,000 |
| Baseline | 1 | `dispatch` (standalone) | 0.834 | 2.675 | 3.007 | 159,042 | 742.5 ops/s | — |
| Baseline | 2 | `dispatch` (standalone) | 0.701 | 2.432 | 2.896 | 158,857 | 937.4 ops/s | — |
| Baseline | 3 | `dispatch` (standalone) | 0.717 | 2.608 | 3.180 | 158,506 | 888.9 ops/s | — |
| Integration | 1 | `dispatch` (standalone) | 0.707 | 2.285 | 3.129 | 158,740 | 970.6 ops/s | — |
| Integration | 2 | `dispatch` (standalone) | 0.757 | 2.121 | 2.859 | 158,957 | 957.1 ops/s | — |
| Integration | 3 | `dispatch` (standalone) | 0.732 | 2.225 | 3.018 | 158,560 | 955.4 ops/s | — |

</details>

### Post-merge benchmark on main

The fast-forward merge put library commit `10a79438235b376d600200c0f755ad9c758c1f88` on `main`.
The benchmark used a clean Release build with the same harness, machine, SDK, and runtime as the paired trials.
The first trial started at 2026-11-29T20:07:27Z. The last trial started at 2026-11-29T20:11:44Z.
Three separate processes ran `all 1000`, and three more ran `dispatch 1000`.
The table reports medians across trials and total counts over the frame budget.

| Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `mount` | 43.992 | 47.820 | 51.012 | 18,950,884 | 22.9 ops/s | — |
| `paint` | 16.535 | 19.951 | 20.278 | 8,354,370 | 57.7 frames/s | 1,649/3,000 |
| `dispatch` | 0.452 | 0.525 | 0.951 | 156,220 | 2,181.0 ops/s | — |
| `input` | 16.760 | 20.161 | 20.725 | 8,519,159 | 56.9 frames/s | 1,878/3,000 |
| `dispatch` (standalone) | 0.874 | 1.870 | 2.439 | 159,461 | 1,001.3 ops/s | — |

<details>
<summary>Individual post-merge trials</summary>

| Trial | Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | `mount` | 43.410 | 47.973 | 51.012 | 18,950,884 | 23.1 ops/s | — |
| 1 | `paint` | 16.535 | 19.919 | 20.278 | 8,351,023 | 57.8 frames/s | 429/1,000 |
| 1 | `dispatch` | 0.441 | 0.508 | 0.951 | 156,220 | 2,209.4 ops/s | — |
| 1 | `input` | 16.734 | 20.364 | 20.873 | 8,515,958 | 56.9 frames/s | 532/1,000 |
| 1 | `dispatch` (standalone) | 0.874 | 1.882 | 2.439 | 159,141 | 989.4 ops/s | — |
| 2 | `mount` | 43.992 | 47.820 | 50.609 | 18,951,260 | 22.8 ops/s | — |
| 2 | `paint` | 16.527 | 19.951 | 20.251 | 8,354,370 | 57.7 frames/s | 423/1,000 |
| 2 | `dispatch` | 0.454 | 0.532 | 0.950 | 156,221 | 2,181.0 ops/s | — |
| 2 | `input` | 16.760 | 20.161 | 20.498 | 8,519,268 | 57.0 frames/s | 542/1,000 |
| 2 | `dispatch` (standalone) | 0.877 | 1.856 | 2.357 | 159,498 | 1,001.3 ops/s | — |
| 3 | `mount` | 44.078 | 46.881 | 51.188 | 18,949,482 | 22.9 ops/s | — |
| 3 | `paint` | 17.077 | 20.578 | 20.952 | 8,354,387 | 56.0 frames/s | 797/1,000 |
| 3 | `dispatch` | 0.452 | 0.525 | 0.970 | 156,220 | 2,156.0 ops/s | — |
| 3 | `input` | 17.289 | 20.136 | 20.725 | 8,519,159 | 55.8 frames/s | 804/1,000 |
| 3 | `dispatch` (standalone) | 0.825 | 1.870 | 2.490 | 159,461 | 1,008.3 ops/s | — |

</details>

### Reuse parent CSS declarations

The renderer reuses the parent's declarations within each render pass and resolves selectors against the current document.
It checks the full ancestor chain when explicit inheritance for a property that does not inherit by default remains unresolved.

The baseline was `73adb18383477209fee82a1fac7d41b7fa9437b4`. The candidate was `fa6aa49b93c75216ba0a7c7a7dba7e67e3a2346e`.
Both clean Release builds used the same benchmark, hardware, SDK, and runtime as the post-merge run.
Each build ran `all 1000` in three separate processes. We reversed the build order for the second pair.
The first trial started at 2026-11-29T21:12:40Z. The last trial started at 2026-11-29T21:19:04Z.
The summary reports medians across trials and total counts over the frame budget.

| Build | Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Baseline | `mount` | 43.968 | 47.799 | 50.282 | 18,950,867 | 22.8 ops/s | — |
| Baseline | `paint` | 16.685 | 20.228 | 20.394 | 8,354,375 | 57.2 frames/s | 1,542/3,000 |
| Baseline | `dispatch` | 0.451 | 0.527 | 0.972 | 156,220 | 2,178.3 ops/s | — |
| Baseline | `input` | 16.821 | 20.169 | 20.576 | 8,519,169 | 56.7 frames/s | 1,736/3,000 |
| Candidate | `mount` | 35.713 | 40.443 | 50.072 | 17,130,193 | 27.7 ops/s | — |
| Candidate | `paint` | 11.784 | 13.304 | 13.833 | 6,530,461 | 86.8 frames/s | 0/3,000 |
| Candidate | `dispatch` | 0.458 | 0.546 | 1.518 | 156,212 | 2,036.6 ops/s | — |
| Candidate | `input` | 11.842 | 14.865 | 15.399 | 6,694,170 | 84.6 frames/s | 0/3,000 |

Standalone `dispatch 1000` trials checked the slower dispatch result from the combined runs.
Standalone dispatch p95 fell from 1.869 to 1.755 ms, and throughput rose from 994.2 to 1,050.5 ops/s.
Each value is the median of three trials.

<details>
<summary>Individual trials</summary>

| Build | Trial | Workload | p50 (ms) | p95 (ms) | p99 (ms) | Bytes/op | Rate | Over 16.67 ms |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Baseline | 1 | `mount` | 43.968 | 47.718 | 50.282 | 18,951,026 | 22.8 ops/s | — |
| Baseline | 1 | `paint` | 16.685 | 20.228 | 20.394 | 8,354,375 | 57.2 frames/s | 513/1,000 |
| Baseline | 1 | `dispatch` | 0.449 | 0.520 | 0.944 | 156,222 | 2,178.3 ops/s | — |
| Baseline | 1 | `input` | 16.821 | 19.825 | 20.576 | 8,519,169 | 56.7 frames/s | 563/1,000 |
| Baseline | 2 | `mount` | 43.907 | 47.799 | 49.836 | 18,950,867 | 22.8 ops/s | — |
| Baseline | 2 | `paint` | 16.690 | 20.259 | 20.856 | 8,354,395 | 57.2 frames/s | 514/1,000 |
| Baseline | 2 | `dispatch` | 0.451 | 0.527 | 0.972 | 156,220 | 2,179.8 ops/s | — |
| Baseline | 2 | `input` | 16.780 | 20.169 | 20.551 | 8,519,243 | 56.8 frames/s | 555/1,000 |
| Baseline | 3 | `mount` | 44.716 | 49.309 | 53.194 | 18,950,624 | 22.4 ops/s | — |
| Baseline | 3 | `paint` | 16.684 | 20.034 | 20.369 | 8,351,043 | 57.2 frames/s | 515/1,000 |
| Baseline | 3 | `dispatch` | 0.457 | 0.826 | 1.057 | 156,211 | 2,096.1 ops/s | — |
| Baseline | 3 | `input` | 16.999 | 20.755 | 21.107 | 8,515,872 | 56.1 frames/s | 618/1,000 |
| Candidate | 1 | `mount` | 36.173 | 40.812 | 50.072 | 17,129,836 | 27.4 ops/s | — |
| Candidate | 1 | `paint` | 11.778 | 13.259 | 13.412 | 6,530,461 | 87.7 frames/s | 0/1,000 |
| Candidate | 1 | `dispatch` | 0.452 | 0.546 | 1.518 | 156,212 | 2,036.6 ops/s | — |
| Candidate | 1 | `input` | 11.882 | 14.865 | 15.441 | 6,694,453 | 84.5 frames/s | 0/1,000 |
| Candidate | 2 | `mount` | 35.700 | 40.142 | 46.272 | 17,131,210 | 27.7 ops/s | — |
| Candidate | 2 | `paint` | 11.784 | 14.338 | 14.567 | 6,530,461 | 85.4 frames/s | 0/1,000 |
| Candidate | 2 | `dispatch` | 0.461 | 0.557 | 1.543 | 156,205 | 1,977.6 ops/s | — |
| Candidate | 2 | `input` | 11.774 | 14.840 | 15.283 | 6,694,170 | 84.9 frames/s | 0/1,000 |
| Candidate | 3 | `mount` | 35.713 | 40.443 | 51.293 | 17,130,193 | 27.7 ops/s | — |
| Candidate | 3 | `paint` | 11.884 | 13.304 | 13.833 | 6,530,461 | 86.8 frames/s | 0/1,000 |
| Candidate | 3 | `dispatch` | 0.458 | 0.538 | 0.973 | 156,216 | 2,136.9 ops/s | — |
| Candidate | 3 | `input` | 11.842 | 14.955 | 15.399 | 6,694,170 | 84.6 frames/s | 0/1,000 |

</details>

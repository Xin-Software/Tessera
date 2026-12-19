# Examples

These standalone applications teach Tessera APIs. Each application runs with the .NET 10 SDK and keeps its data in memory. Run commands from the repository root in an interactive terminal.

| Application | What it shows | Command |
| --- | --- | --- |
| [Native counter](examples/Tessera.Examples.NativeCounter/README.md) | Native nodes, terminal input, and rendering. | `dotnet run --project examples/Tessera.Examples.NativeCounter` |
| [Native file explorer](examples/Tessera.Examples.FileExplorer/README.md) | Input and resize events, with safe directory browsing. | `dotnet run --project examples/Tessera.Examples.FileExplorer` |
| [Blazor counter](examples/Tessera.Examples.BlazorCounter/README.md) | Component state and events. | `dotnet run --project examples/Tessera.Examples.BlazorCounter` |
| [Task manager](examples/Tessera.Examples.Blazor/README.md) | Shared state and routed Razor views. | `dotnet run --project examples/Tessera.Examples.Blazor` |
| [Log viewer](examples/Tessera.Examples.LogViewer/README.md) | Periodic updates, filters, and bounded history. | `dotnet run --project examples/Tessera.Examples.LogViewer` |
| [Dashboard](examples/Tessera.Examples.Dashboard/README.md) | Components, changing measurements, and a chart. | `dotnet run --project examples/Tessera.Examples.Dashboard` |
| [Palette builder](examples/Tessera.Examples.JSInterop/README.md) | JavaScript interop and color previews. | `dotnet run --project examples/Tessera.Examples.JSInterop` |

See [terminal verification](docs/examples/verification.md) for checks and limitations. The demo projects are documented in [DEMOS.md](DEMOS.md). The headless performance benchmark examples ([Core performance](examples/Tessera.Examples.Performance/README.md) and [Blazor performance](examples/Tessera.Examples.BlazorPerformance/README.md)) and recorded measurements are documented in [PERFORMANCE.md](PERFORMANCE.md).

## Task manager

Use Tab to move focus. Type a title and press Enter to add a task. Press Space on a checkbox to toggle completion. Press Enter on Remove to delete a task. The About link opens a second view with the shared completion count. Press Esc to exit.

To build a Razor app, create a .NET 10 executable with `Microsoft.NET.Sdk.Razor`. Reference `src/Tessera.Blazor/Tessera.Blazor.csproj` and `Microsoft.AspNetCore.App`.

```razor
@using Microsoft.AspNetCore.Components.Web

<button @onclick="Increment">Count: @count</button>

@code {
    private int count;
    private void Increment() => count++;
}
```

Import the component namespace in `Program.cs`. Start the host with `await Tessera.Blazor.TesseraApp.RunAsync<Counter>();`.

For headless use, open `TesseraBlazorSession.OpenAsync<Counter>(80, 24)`. Send keys with `HandleKeyAsync` and inspect the buffer from `RenderAsync`. The adapter targets the .NET 10 Blazor render-batch API.

## Palette builder

Run the JavaScript interop example. Type `#f80` and press Enter. The module paints an orange swatch and returns RGB values. Use the controls to add, select, and remove colors.

`Tessera.Blazor` supplies `IJSRuntime`. Each session creates a Jint engine on first use. Register an ES module at startup with `AddTesseraJavaScriptModule`.

JavaScript can query the live document and use element handles. Modules run on the component dispatcher and share state within one session. Browser script tags, network requests, timers, and JavaScript-to-.NET callbacks are outside the current adapter.

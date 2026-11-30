using Tessera.Core.Interactivity;
using Tessera.Drivers.AnsiTerminal;
using Tessera.Examples.FileExplorer;

await using var display = new AnsiTerminalDriver();
await using var input = new AnsiInputDriver();
await using var queue = new InputEventQueue();
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
await display.InitializeAsync();
var (width, height) = display.GetDisplaySize();
var explorer = new Explorer(args.Length > 0 ? args[0] : Environment.CurrentDirectory, width, height);
var inputTask = input.RunAsync(queue, cancellation.Token).AsTask();
try
{
    while (!explorer.ExitRequested && !cancellation.IsCancellationRequested)
    {
        while (queue.TryDequeue(out var ev)) await explorer.DispatchAsync(ev, cancellation.Token);
        await display.RenderAsync(explorer.Render(), cancellation.Token);
        await Task.Delay(50, cancellation.Token);
    }
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
finally
{
    cancellation.Cancel();
    try { await inputTask; } catch (OperationCanceledException) { }
}

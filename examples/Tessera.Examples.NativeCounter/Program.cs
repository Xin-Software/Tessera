using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Examples.NativeCounter;
using Tessera.Drivers.AnsiTerminal;

var app = new CounterApp();
await using var queue = new InputEventQueue();
await using var input = new AnsiInputDriver();
await using var display = new AnsiTerminalDriver();
await display.InitializeAsync();
using var cancellation = new CancellationTokenSource();
var inputTask = input.RunAsync(queue, cancellation.Token).AsTask();
try
{
    while (!app.ExitRequested)
    {
        while (queue.TryDequeue(out var inputEvent))
        {
            await app.SendAsync(inputEvent, cancellation.Token);
        }
        var (width, height) = display.GetDisplaySize();
        await display.RenderAsync(app.Render(Math.Max(1, width), Math.Max(1, height)), cancellation.Token);
        await Task.Delay(50, cancellation.Token);
    }
}
finally
{
    cancellation.Cancel();
    try { await inputTask; } catch (OperationCanceledException) { }
}

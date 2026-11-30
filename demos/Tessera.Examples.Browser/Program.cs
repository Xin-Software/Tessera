using Tessera.Drivers.AnsiTerminal;
using Tessera.Examples.Browser;

const string usage = "Usage: dotnet run --project demos/Tessera.Examples.Browser -- [local-path | http(s)://address]";
if (args is ["--help"] or ["-h"])
{
    Console.WriteLine(usage);
    return 0;
}
if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith('-')))
{
    Console.Error.WriteLine(usage);
    return 2;
}
if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("The browser needs an interactive terminal. For plain-text snapshots use Tessera.Examples.HtmlAnsiTerminal --text.");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
using var browser = new Browser(http);
await using var display = new AnsiTerminalDriver();
await using var input = new AnsiInputDriver();
try
{
    var (width, height) = display.GetDisplaySize();
    browser.Resize(width > 0 ? width : 80, height > 0 ? Math.Max(1, height - 2) : 22);
    var start = args.SingleOrDefault() ?? Path.Combine(AppContext.BaseDirectory, "Pages", "start.html");
    await browser.OpenAsync(start, stop.Token);
    var window = new BrowserWindow(browser, display, stop);
    await input.RunAsync(window, stop.Token, window.PaintAnimationAsync);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
return 0;

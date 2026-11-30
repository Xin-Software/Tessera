using System.Text;
using Tessera.Drivers.AnsiTerminal;
using Tessera.Html;

const string usage = "Usage: dotnet run --project demos/Tessera.Examples.HtmlAnsiTerminal -- [--text] [file.html | -]";
if (args.Contains("--help"))
{
    Console.WriteLine(usage);
    return 0;
}
var files = args.Where(a => a != "--text").ToArray();
if (files.Length > 1 || files.Any(f => f.StartsWith('-') && f != "-"))
{
    Console.Error.WriteLine(usage);
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
try
{
    var path = files.SingleOrDefault() ?? Path.Combine(AppContext.BaseDirectory, "welcome.html");
    var html = path == "-" ? await Console.In.ReadToEndAsync(stop.Token) : null;
    var renderer = new HtmlTerminalRenderer();
    Task<HtmlTerminalSession> Open(int width, int height) => html is null
        ? renderer.OpenFileAsync(path, width, height, stop.Token) : renderer.OpenAsync(html, width, height, stop.Token);
    if (args.Contains("--text") || Console.IsOutputRedirected || Console.IsInputRedirected || path == "-")
    {
        using var session = await Open(80, 24);
        var frame = session.Render(stop.Token);
        var lines = new string[frame.Height];
        for (int y = 0; y < frame.Height; y++)
        {
            var line = new StringBuilder();
            for (int x = 0; x < frame.Width; x++)
                line.Append(frame[x, y].Rune.ToString());
            lines[y] = line.ToString().TrimEnd();
        }
        int last = Array.FindLastIndex(lines, line => line.Length > 0);
        for (int y = 0; y <= last; y++)
            Console.WriteLine(lines[y]);
    }
    else
    {
        await using var display = new AnsiTerminalDriver();
        await using var input = new AnsiInputDriver();
        var (width, height) = display.GetDisplaySize();
        using var session = await Open(width > 0 ? width : 80, height > 0 ? height : 24);
        await new Viewer(session, display).RunAsync(input, stop.Token);
    }
    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

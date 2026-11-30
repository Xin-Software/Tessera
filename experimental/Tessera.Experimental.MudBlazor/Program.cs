using MudBlazor.Services;
using Microsoft.Extensions.DependencyInjection;
using Tessera.Blazor;
using Tessera.Core.Interactivity.Events;
using Tessera.Experimental.MudBlazor;

var css = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "MudBlazor.min.css"));
var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "MudBlazor.min.js"));
var assets = new MudAssets(css);
void Configure(IServiceCollection services)
{
    services.AddMudServices();
    services.AddSingleton(assets);
    services.AddTesseraJavaScriptModule("./mudblazor.js", script);
}

if (args.Contains("--headless") || args.Contains("--check"))
{
    await using var session = await TesseraBlazorSession.OpenAsync<App>(80, 24, Configure);
    if (args.Contains("--check"))
    {
        await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Spacebar, ' ', 0));
        await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\t', 0));
        await session.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Enter, '\r', 0));
        var screen = (await session.RenderAsync()).ToString();
        Console.WriteLine(screen.Contains("Count: 1")
            ? "Button: activated with Enter."
            : "Button: activated state was not visible in the viewport.");
        Console.WriteLine(screen.Contains("Hello, Tessera!")
            ? "Checkbox: activated with Space."
            : "Checkbox: did not activate with Space.");
    }
    else Console.WriteLine(await session.RenderAsync());
    Console.WriteLine($"JavaScript: {assets.ScriptStatus}");
}
else
{
    await TesseraApp.RunAsync<App>(Configure);
}

using Tessera.Blazor;
using Tessera.Examples.JSInterop;

var source = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "swatch.js"));
await TesseraApp.RunAsync<App>(services => services.AddTesseraJavaScriptModule("./swatch.js", source));

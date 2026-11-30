using Microsoft.Extensions.DependencyInjection;
using Tessera.Blazor;
using Tessera.Examples.Blazor;

await TesseraApp.RunAsync<App>(services => services.AddScoped<TaskList>());

using Microsoft.Extensions.DependencyInjection;
using Tessera.Blazor;
using Tessera.Examples.Dashboard;

await TesseraApp.RunAsync<Dashboard>(services => services.AddSingleton<IMeasurementSource, SimulatedMeasurements>());

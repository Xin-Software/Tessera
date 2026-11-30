using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Interactivity.Events;
using Tessera.Examples.Dashboard;
using Xunit;
using static Tessera.Blazor.Tests.ScreenReader;

namespace Tessera.Blazor.Tests;

public sealed class DashboardTests
{
    [Fact]
    public async Task MeasurementsAndChartUpdateAndPauseAndResume()
    {
        var source = new ManualMeasurements();
        await using var app = await TesseraBlazorSession.OpenAsync<Dashboard>(80, 24,
            services => services.AddSingleton<IMeasurementSource>(source));
        Assert.Contains("Temperature: 20 C", await Screen(app));
        Assert.Contains("History: 20", await Screen(app));
        Assert.Contains("Humidity: 50 %", await Screen(app));
        Assert.Contains("▄", await Screen(app));
        source.Publish(25, 60);
        Assert.Contains("Temperature: 25 C", await Screen(app));
        Assert.Contains("History: 20 25", await Screen(app));
        await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Tab, '\0', 0));
        await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Enter, '\0', 0));
        Assert.Contains("Paused", await Screen(app));
        source.Publish(30, 70);
        Assert.Contains("Temperature: 25 C", await Screen(app));
        await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Enter, '\0', 0));
        source.Publish(30, 70);
        Assert.Contains("Temperature: 30 C", await Screen(app));
        Assert.Contains("History: 20 25 30", await Screen(app));
        await app.ResizeAsync(60, 24);
        Assert.Contains("Temperature: 30 C", await Screen(app));
        Assert.Contains("Pause", await Screen(app));
    }



    private sealed class ManualMeasurements : IMeasurementSource
    {
        public event Action<Measurement>? Changed;
        public void Publish(int temperature, int humidity) => Changed?.Invoke(new(temperature, humidity));
    }
}

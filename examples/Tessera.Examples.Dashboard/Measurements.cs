namespace Tessera.Examples.Dashboard;

public readonly record struct Measurement(int Temperature, int Humidity);

public interface IMeasurementSource
{
    event Action<Measurement>? Changed;
}

public sealed class SimulatedMeasurements : IMeasurementSource, IDisposable
{
    private readonly Timer timer;
    private int step;
    public event Action<Measurement>? Changed;

    public SimulatedMeasurements() => timer = new Timer(_ =>
    {
        var n = Interlocked.Increment(ref step);
        Changed?.Invoke(new(20 + (int)(5 * Math.Sin(n / 3.0)), 50 + (int)(10 * Math.Cos(n / 4.0))));
    }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

    public void Dispose() => timer.Dispose();
}

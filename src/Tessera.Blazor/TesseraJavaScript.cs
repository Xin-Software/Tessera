using Microsoft.Extensions.DependencyInjection;

namespace Tessera.Blazor;

public static class TesseraJavaScript
{
    /// <summary>Register app-owned ES module source for Blazor's JS.InvokeAsync("import", specifier).</summary>
    public static IServiceCollection AddTesseraJavaScriptModule(this IServiceCollection services, string specifier, string source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(specifier);
        ArgumentNullException.ThrowIfNull(source);
        return services.AddSingleton(new AppModule(specifier, source));
    }

    internal sealed record AppModule(string Specifier, string Source);
}

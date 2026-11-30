using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Values;
using Tessera.Css.Values;

namespace Tessera.Css;

public static class DependencyInjection
{
    public static IServiceCollection AddCss(this IServiceCollection services)
    {
        // Add unit conversions
        services.AddSingleton<IUnitConversion, PxUnitConversion>();
        services.AddSingleton<IUnitConversion, EmUnitConversion>();
        services.AddSingleton<IUnitConversion, RemUnitConversion>();

        return services;
    }
}
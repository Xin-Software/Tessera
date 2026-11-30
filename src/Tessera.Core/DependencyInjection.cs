using Microsoft.Extensions.DependencyInjection;
using Tessera.Core.Diagnostics;
using Tessera.Core.Interactivity;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Grid;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Values;

namespace Tessera.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddTesseraCore(this IServiceCollection services)
    {
        services.AddSingleton<IDiagnosticSink>(NullDiagnosticSink.Instance);

        // Values / properties
        services.AddSingleton<IUnitConverter, UnitConverter>();
        services.AddSingleton<IAmbientPropertyContext>(AmbientPropertyContext.Empty);
        services.AddSingleton<IPropertyResolver, PropertyResolver>();

        // Layout
        services.AddSingleton<ILayoutAlgorithm, LeafLayoutAlgorithm>();
        services.AddSingleton<ILayoutAlgorithm, LinearLayoutAlgorithm>();
        services.AddSingleton<ILayoutAlgorithm, GridLayoutAlgorithm>();
        services.AddSingleton<LayoutEngine>();
        services.AddSingleton(typeof(LayoutContext), sp => sp.GetRequiredService<LayoutEngine>().CreateContext(
            sp.GetRequiredService<IUnitConverter>(),
            sp.GetRequiredService<IPropertyResolver>()));

        // Rendering
        services.AddSingleton<RenderTreeEngine>();
        services.AddSingleton<SceneRenderEngine>();

        // Invalidation
        services.AddSingleton<InvalidationService>();
        services.AddSingleton<IInvalidationSink>(sp => sp.GetRequiredService<InvalidationService>());

        // Input queue
        services.AddSingleton<InputEventQueue>();
        services.AddSingleton<IInputEventSink>(sp => sp.GetRequiredService<InputEventQueue>());
        services.AddSingleton<IInputEventSource>(sp => sp.GetRequiredService<InputEventQueue>());

        // Interactivity
        services.AddSingleton<KeyFocusService>();
        services.AddTransient<EventDispatcher>();

        // Scheduling policy
        services.AddSingleton<FrameScheduler>();

        // Pipeline stages (FramePipeline itself is app-specific due to root/scene/presenter)
        services.AddTransient<LayoutStage>();
        services.AddTransient<RenderStage>();
        services.AddTransient<UpdateStage>();

        // Frame loop
        services.AddSingleton(sp => FrameLoopOptions.EventDriven() with
        {
            DiagnosticSink = sp.GetService<IDiagnosticSink>()
        });
        services.AddSingleton<FrameLoop>();

        return services;
    }
}
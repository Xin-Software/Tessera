using Tessera.Core.Geometry;
using Tessera.Core.Surface;

namespace Tessera.Core.Rendering;

public sealed class SceneRenderEngine
{
    private readonly RenderTreeEngine _treeEngine;

    public SceneRenderEngine(RenderTreeEngine treeEngine)
    {
        _treeEngine = treeEngine ?? throw new ArgumentNullException(nameof(treeEngine));
    }

    public CellBuffer Render(RenderScene scene, in RenderContext context)
        => RenderCore(scene, in context, region: null);

    internal CellBuffer RenderRegion(RenderScene scene, in RenderContext context, Rectangle region)
        => RenderCore(scene, in context, region);

    private CellBuffer RenderCore(RenderScene scene, in RenderContext context, Rectangle? region)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Trees.Count == 1)
            return _treeEngine.RenderForScene(scene.Trees[0], in context, region);

        var sceneLayers = new LayeredCellBuffer(
            region?.Width ?? context.Viewport.Width,
            region?.Height ?? context.Viewport.Height);

        foreach (var tree in scene.Trees.OrderBy(static t => t.ZIndex))
        {
            var treeBuffer = region is { } target
                ? _treeEngine.RenderRegion(tree, in context, target)
                : _treeEngine.Render(tree, in context);
            sceneLayers.GetLayer(tree.ZIndex).Blit(treeBuffer, destX: 0, destY: 0);
        }

        return sceneLayers.MergeDown();
    }

    public async ValueTask<CellBuffer> RenderAsync(RenderScene scene, RenderContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var trees = scene.Trees.ToArray();
        if (trees.Length == 1)
        {
            return await Task.Run(
                () => _treeEngine.RenderForScene(trees[0], in context, region: null),
                cancellationToken).ConfigureAwait(false);
        }

        var tasks = new Task<(int Z, CellBuffer Buffer)>[trees.Length];

        for (var i = 0; i < trees.Length; i++)
        {
            var t = trees[i];
            tasks[i] = Task.Run(
                () => (t.ZIndex, _treeEngine.Render(t, in context)),
                cancellationToken);
        }

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        var sceneLayers = new LayeredCellBuffer(context.Viewport.Width, context.Viewport.Height);
        foreach (var (z, buffer) in results.OrderBy(static r => r.Z))
        {
            sceneLayers.GetLayer(z).Blit(buffer, destX: 0, destY: 0);
        }

        return sceneLayers.MergeDown();
    }
}

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using StbImageNext;
using StbImageNext.Encoders;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Surface;
using Tessera.Core.Values;
using Xunit;
using static Tessera.Blazor.Tests.ScreenReader;

namespace Tessera.Blazor.Tests;

public sealed class ImageTests
{
    private static readonly RgbaColor Red = new(255, 0, 0);
    private static readonly RgbaColor Blue = new(0, 0, 255);

    [Fact]
    public async Task ImagesFollowRazorSourceChangesAndMarkupReplacement()
    {
        await using var app = await OpenImageFixture();

        await AssertSwatch(app, Red);
        await Advance(app);
        Assert.Contains("Updates: 1", await Screen(app));
        Assert.Contains("Additional text", await Screen(app));
        await AssertSwatch(app, Red);
        await Advance(app);
        await AssertSwatch(app, Blue);
        await Advance(app);
        await AssertNoSwatch(app);
        await Advance(app);
        await AssertSwatch(app, Red);
        await Advance(app);
        await AssertNoSwatch(app);
    }

    [Fact]
    public async Task ImagesFollowJavaScriptChangesWithoutARazorBatch()
    {
        var mounted = new TaskCompletionSource<IJSRuntime>();
        await using var app = await OpenImageFixture(js => mounted.SetResult(js));
        var runtime = await mounted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await using var module = await runtime.InvokeAsync<IJSObjectReference>("import", "./image-test.js");

        await AssertSwatch(app, Red);
        await module.InvokeVoidAsync("replaceSource", DataUrl(Blue));
        var updated = await app.RenderIfDueAsync();
        Assert.NotNull(updated);
        Assert.True(HasColor(updated, Blue), $"Updated image color was absent from: {updated}");
        await module.InvokeVoidAsync("removeSource");
        Assert.Contains("Image fallback", await Screen(app));
        await module.InvokeVoidAsync("replaceSource", DataUrl(Red));
        await AssertSwatch(app, Red);
        await module.InvokeVoidAsync("clearGallery");
        await AssertNoSwatch(app);
    }

    private static Task<TesseraBlazorSession> OpenImageFixture(Action<IJSRuntime>? ready = null) =>
        TesseraBlazorSession.OpenAsync<ImageFixture>(32, 8, services =>
            services.AddTesseraJavaScriptModule("./image-test.js", """
                export function replaceSource(source) { document.getElementById('swatch').setAttribute('src', source); }
                export function removeSource() { document.getElementById('swatch').removeAttribute('src'); }
                export function clearGallery() { document.getElementById('gallery').textContent = ''; }
                """), ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(ImageFixture.FirstSource)] = DataUrl(Red),
                [nameof(ImageFixture.SecondSource)] = DataUrl(Blue),
                [nameof(ImageFixture.Ready)] = ready
            }));

    private static async Task Advance(TesseraBlazorSession app) =>
        Assert.True(await app.HandleKeyAsync(new KeyPressEvent(ConsoleKey.Enter, '\r', 0)));

    private static async Task AssertSwatch(TesseraBlazorSession app, RgbaColor color)
    {
        var frame = await app.RenderAsync();
        Assert.True(HasColor(frame, color), $"Image color {color} was absent from: {frame}");
    }

    private static async Task AssertNoSwatch(TesseraBlazorSession app)
    {
        var frame = await app.RenderAsync();
        Assert.False(HasColor(frame, Red));
        Assert.False(HasColor(frame, Blue));
    }

    private static bool HasColor(CellBuffer frame, RgbaColor color) =>
        (from y in Enumerable.Range(0, frame.Height)
         from x in Enumerable.Range(0, frame.Width)
         select frame[x, y].Foreground).Contains(color);

    private static string DataUrl(RgbaColor color)
    {
        var pixels = new byte[8 * 16 * 4];
        for (int i = 0; i < pixels.Length; i += 4)
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (color.R, color.G, color.B, color.A);
        var encoded = PngEncoder.EncodeToByteArray(pixels, 8, 16, ColorComponents.RedGreenBlueAlpha);
        return "data:image/png;base64," + Convert.ToBase64String(encoded);
    }
}

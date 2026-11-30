using System.Net;
using AngleSharp.Dom;
using StbImageNext;
using StbImageNext.Encoders;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Html.Tests;

public sealed class HtmlImageTests
{
    // Each 8x16 tile is one terminal cell. The first contains a red majority and blue minority.
    private static byte[] TestPattern()
    {
        byte[] pixels = new byte[32 * 16 * 4];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 32; x++)
        {
            int i = (y * 32 + x) * 4;
            var color = x switch
            {
                < 6 => new RgbaColor(255, 0, 0),
                < 8 => new RgbaColor(0, 0, 255),
                < 16 => new RgbaColor(255, 255, 255),
                < 24 => new RgbaColor(0, 0, 0),
                _ => RgbaColor.Transparent
            };
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (color.R, color.G, color.B, color.A);
        }
        return PngEncoder.EncodeToByteArray(pixels, 32, 16, ColorComponents.RedGreenBlueAlpha);
    }

    [Fact]
    public async Task InlineDataProducesColoredAsciiAndPreservesTransparentPageBackground()
    {
        var data = Convert.ToBase64String(TestPattern());
        using var page = await new HtmlTerminalRenderer().OpenAsync(
            $"<style>*{{margin:0}}body{{background:#123456}}</style><img src='data:image/png;base64,{data}' alt='missing'><div>end</div>", 15, 5);
        var frame = page.Render();
        Assert.Equal(new RgbaColor(255, 0, 0), frame[0, 0].Foreground);
        Assert.Equal('@', frame[1, 0].Rune.Value);
        Assert.Equal('.', frame[2, 0].Rune.Value);
        Assert.Equal(' ', frame[3, 0].Rune.Value);
        Assert.Equal(new RgbaColor(0x12, 0x34, 0x56), frame[3, 0].Background);
        Assert.Equal('e', frame[0, 1].Rune.Value);
    }

    [Fact]
    public async Task FixedImageUsesItsCssWidthAndIntrinsicAspectRatio()
    {
        var data = Convert.ToBase64String(TestPattern());
        using var page = await new HtmlTerminalRenderer().OpenAsync(
            $"<img style='position:fixed;bottom:0;right:0;width:64px' src='data:image/png;base64,{data}'>", 16, 6);
        var frame = page.Render();
        Assert.Equal('@', frame[10, 4].Rune.Value);
        Assert.Equal('@', frame[11, 5].Rune.Value);
        Assert.Equal('.', frame[13, 5].Rune.Value);
    }

    [Fact]
    public async Task RelativeFileSurvivesResizeAndCssWidthOverridesHtmlWidth()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var png = Path.Combine(dir.FullName, "swatch.png");
            var html = Path.Combine(dir.FullName, "page.html");
            await File.WriteAllBytesAsync(png, TestPattern());
            await File.WriteAllTextAsync(html, "<style>*{margin:0} img{width:64px}</style><img width=32 src='swatch.png'><div>end</div>");
            using var page = await new HtmlTerminalRenderer().OpenFileAsync(html, 12, 6);
            Assert.Equal('e', page.Render()[0, 2].Rune.Value);
            File.Delete(png);
            page.Resize(4, 6);
            Assert.Equal('e', page.RenderViewport(0).Frame[0, 1].Rune.Value);
            Assert.Equal('@', page.Render()[1, 0].Rune.Value);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task WebImagesResolveAgainstBaseAndOnlyNewSourcesNeedLoading()
    {
        var calls = new List<Uri>();
        using var http = new HttpClient(new Handler((request, token) =>
        {
            calls.Add(request.RequestUri!);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(TestPattern()) };
        }));
        using var page = await new HtmlTerminalRenderer(http).OpenAsync(
            "<base href='/assets/'><style>*{margin:0}</style><img src=a><img src=a><div><img src='file:///never' alt='blocked'></div>",
            new Uri("https://example.test/docs/home"), 20, 10);
        Assert.Equal("https://example.test/assets/a", Assert.Single(calls).AbsoluteUri);
        var frame = page.RenderViewport(0).Frame;
        Assert.Equal('@', frame[1, 0].Rune.Value);
        Assert.Equal('b', frame[0, 2].Rune.Value);
        page.Document.QuerySelector("img")!.SetAttribute("src", "b");
        await page.RefreshImagesAsync();
        Assert.Equal("https://example.test/assets/b", calls[1].AbsoluteUri);
        await page.RefreshImagesAsync();
        Assert.Equal(2, calls.Count);

        page.Document.QuerySelector("base")!.SetAttribute("href", "/new-assets/");
        await page.RefreshImagesAsync();
        Assert.Equal(["/new-assets/b", "/new-assets/a"], calls.Skip(2).Select(uri => uri.AbsolutePath));
    }

    [Fact]
    public async Task StandaloneImageUsesSuppliedStreamAndScrollsWithoutFetchingItAgain()
    {
        using var http = new HttpClient(new Handler((_, _) => throw new InvalidOperationException("Unexpected HTTP request")));
        using var encoded = new MemoryStream(PngEncoder.EncodeToByteArray(
            Enumerable.Repeat((byte)255, 8 * 80 * 4).ToArray(), 8, 80, ColorComponents.RedGreenBlueAlpha));
        using var page = await new HtmlTerminalRenderer(http).OpenImageAsync(
            encoded, new Uri("https://example.test/picture.png"), 12, 2);
        var (frame, top) = page.RenderViewport(int.MaxValue);
        Assert.Equal(3, top);
        Assert.Equal('@', frame[0, 1].Rune.Value);
        await page.RefreshImagesAsync();
        Assert.True(encoded.CanRead);
    }

    [Fact]
    public async Task OversizedDimensionsInAnImageHeaderFallBackBeforeDecode()
    {
        var png = TestPattern();
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), 2_000_000);
        var frame = await new HtmlTerminalRenderer().RenderAsync(
            $"<style>*{{margin:0}}</style><img src='data:image/png;base64,{Convert.ToBase64String(png)}' alt=oversized>", 16, 2);
        Assert.Contains("oversized", frame.ToString());
    }

    [Theory]
    [InlineData("data:image/png;base64,invalid!")]
    [InlineData("data:image/png;base64,iVBORw0KGgo=")]
    [InlineData("https://example.test/not-fetched.png")]
    public async Task UnavailableImageKeepsInlineAltText(string source)
    {
        var frame = await new HtmlTerminalRenderer().RenderAsync(
            $"<style>*{{margin:0}}</style>A<img src='{source}' alt='map'>B", 10, 2);
        Assert.Contains("AmapB", frame.ToString());
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request, cancellationToken));
    }
}

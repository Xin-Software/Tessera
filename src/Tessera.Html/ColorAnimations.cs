using System.Globalization;
using AngleSharp.Css;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using Tessera.Core.Values;
using Tessera.Css.Parsing;

namespace Tessera.Html;

// The DOM and its cascaded declarations stay untouched. Each paint samples all elements at one instant.
internal sealed class ColorAnimations(TimeProvider clock)
{
    private sealed record Playback(string Name, long Sample, double Elapsed, bool Paused);
    private sealed record Colors(SortedDictionary<double, RgbaColor> Foreground, SortedDictionary<double, RgbaColor> Background);

    private Dictionary<IElement, Playback> _previous = [];
    private Dictionary<IElement, Playback> _current = [];
    private readonly Dictionary<string, Colors> _rules = new(StringComparer.Ordinal);
    private readonly HashSet<IElement> _animatedForeground = [];
    private bool _needsFrame;
    private long _sample;
    private long _nextFrame = long.MaxValue;

    public bool FrameDue => clock.GetTimestamp() >= Volatile.Read(ref _nextFrame);

    public void BeginFrame(IDocument document, IRenderDevice device)
    {
        _sample = clock.GetTimestamp();
        _needsFrame = false;
        (_previous, _current) = (_current, _previous);
        _current.Clear();
        _rules.Clear();
        _animatedForeground.Clear();
        foreach (var sheet in document.StyleSheets.OfType<ICssStyleSheet>())
            if (!sheet.IsDisabled && (sheet.Media.Length == 0 || document.DefaultView!.MatchMedia(sheet.Media.MediaText).IsMatched))
                ReadRules(sheet.Rules, device);
    }

    public void EndFrame() => Volatile.Write(ref _nextFrame,
        _needsFrame ? _sample + Math.Max(1, clock.TimestampFrequency / 12) : long.MaxValue);

    private void ReadRules(ICssRuleList rules, IRenderDevice device)
    {
        foreach (var rule in rules)
        {
            if (rule is ICssMediaRule media && media.IsValid(device)) ReadRules(media.Rules, device);
            if (rule is ICssSupportsRule supports && supports.IsValid(device)) ReadRules(supports.Rules, device);
            if (rule is not ICssKeyframesRule frames) continue;
            var colors = new Colors([], []);
            foreach (var frame in frames.Rules.OfType<ICssKeyframeRule>())
            {
                foreach (var offset in frame.Key.Stops)
                {
                    if (CssColorParser.TryParse(frame.Style.GetPropertyValue("color"), out var fg))
                        colors.Foreground[offset] = fg;
                    if (CssColorParser.TryParse(frame.Style.GetPropertyValue("background-color"), out var bg))
                        colors.Background[offset] = bg;
                }
            }
            _rules[frames.Name] = colors;
        }
    }

    public ElementStyle Apply(IElement element, IStyleCollection styles, ICssStyleDeclaration css, ElementStyle style, Ink parent)
    {
        if (_rules.Count == 0 || style.Hidden) return style;
        // A descendant inherits the sampled foreground unless it specifies its own color.
        if (element.ParentElement is { } ancestor && _animatedForeground.Contains(ancestor) &&
            styles.ComputeExplicitStyle(element).GetPropertyValue("color") is "" or "inherit" or "unset" or "currentcolor")
        {
            _animatedForeground.Add(element);
            style = style with
            {
                Paint = style.Paint with { ForegroundColor = parent.Foreground },
                Ink = style.Ink with { Foreground = parent.Foreground }
            };
        }
        var name = css.GetPropertyValue("animation-name");
        if (!_rules.TryGetValue(name, out var colors)) return style;
        bool foreground = colors.Foreground.Count > 0 && css.GetPropertyPriority("color") != "important";
        bool background = colors.Background.Count > 0 && css.GetPropertyPriority("background-color") != "important";
        if (!foreground && !background) return style;
        double duration = Milliseconds(css.GetPropertyValue("animation-duration"));
        if (duration <= 0) return style;
        string timing = css.GetPropertyValue("animation-timing-function");
        if (timing is not ("" or "initial" or "linear" or "ease" or "ease-in" or "ease-out" or "ease-in-out")) return style;

        bool paused = css.GetPropertyValue("animation-play-state") == "paused";
        double elapsed = 0;
        if (_previous.TryGetValue(element, out var previous) && previous.Name == name)
            elapsed = previous.Elapsed + (previous.Paused ? 0 : clock.GetElapsedTime(previous.Sample, _sample).TotalMilliseconds);
        _current[element] = new Playback(name, _sample, elapsed, paused);
        var countText = css.GetPropertyValue("animation-iteration-count");
        double count = countText == "infinite" ? double.PositiveInfinity : Number(countText, 1);
        if (count <= 0) return style;
        double cycles = (elapsed - Milliseconds(css.GetPropertyValue("animation-delay"))) / duration;
        bool ended = cycles >= count;
        _needsFrame |= !paused && !ended;
        var fill = css.GetPropertyValue("animation-fill-mode");
        if ((cycles < 0 && fill is not ("backwards" or "both")) || (ended && fill is not ("forwards" or "both")))
            return style;

        cycles = Math.Clamp(cycles, 0, count);
        double iteration = ended ? Math.Ceiling(count) - 1 : Math.Floor(cycles);
        double progress = cycles - iteration;
        var direction = css.GetPropertyValue("animation-direction");
        if (direction == "reverse" || (direction == "alternate" && iteration % 2 == 1)
            || (direction == "alternate-reverse" && iteration % 2 == 0)) progress = 1 - progress;

        if (foreground) _animatedForeground.Add(element);
        var fg = foreground ? Sample(colors.Foreground, style.Ink.Foreground, progress, timing) : style.Ink.Foreground;
        var bg = background ? Sample(colors.Background, style.Paint.BackgroundColor, progress, timing) : style.Paint.BackgroundColor;
        return style with
        {
            Paint = style.Paint with { ForegroundColor = fg, BackgroundColor = bg },
            Ink = style.Ink with { Foreground = fg, Background = bg.A == 0 ? parent.Background : bg }
        };
    }

    private static double Number(string text, double fallback) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : fallback;

    private static double Milliseconds(string time) => time.EndsWith("ms", StringComparison.Ordinal) ? Number(time[..^2], 0)
        : time.EndsWith('s') ? Number(time[..^1], 0) * 1000 : 0;

    private static RgbaColor Sample(SortedDictionary<double, RgbaColor> stops, RgbaColor underlying, double progress, string timing)
    {
        double start = 0, end = 1;
        RgbaColor from = underlying, to = underlying;
        foreach (var (offset, color) in stops)
        {
            if (progress == offset) return color;
            if (offset > progress) { end = offset; to = color; break; }
            start = offset;
            from = color;
        }
        double t = Ease((progress - start) / (end - start), timing);
        double alpha = from.A + (to.A - from.A) * t;
        if (alpha == 0) return RgbaColor.Transparent;
        byte Mix(byte a, byte b) => (byte)Math.Round((a * from.A * (1 - t) + b * to.A * t) / alpha);
        return new RgbaColor(Mix(from.R, to.R), Mix(from.G, to.G), Mix(from.B, to.B), (byte)Math.Round(alpha));
    }

    private static double Ease(double x, string timing)
    {
        if (timing == "linear" || x is 0 or 1) return x;
        var (x1, y1, x2, y2) = timing switch
        {
            "ease-in" => (0.42, 0d, 1d, 1d),
            "ease-out" => (0d, 0d, 0.58, 1d),
            "ease-in-out" => (0.42, 0d, 0.58, 1d),
            _ => (0.25, 0.1, 0.25, 1d)
        };
        static double Bezier(double t, double p, double q) =>
            3 * (1 - t) * (1 - t) * t * p + 3 * (1 - t) * t * t * q + t * t * t;
        double low = 0, high = 1;
        for (int i = 0; i < 16; i++)
        {
            double mid = (low + high) / 2;
            if (Bezier(mid, x1, x2) < x) low = mid;
            else high = mid;
        }
        return Bezier((low + high) / 2, y1, y2);
    }
}

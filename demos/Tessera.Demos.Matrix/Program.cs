using System.Diagnostics;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Drivers.AnsiTerminal;

var cts = new CancellationTokenSource();

await using var driver = new AnsiTerminalDriver();
await driver.InitializeAsync(cts.Token);

var rng = new Random();
var stopwatch = Stopwatch.StartNew();
var lastTime = stopwatch.Elapsed.TotalSeconds;

CellBuffer? buffer = null;
List<Column> columns = new();

const double MinSpeed = 5.0;  // cells per second
const double MaxSpeed = 15.0;
const int MinTail = 6;
const int MaxTail = 18;
const double HeadGlyphChangeChance = 0.08;

static char RandomGlyph(Random rng)
{
	const string glyphs = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
	return glyphs[rng.Next(glyphs.Length)];
}

static double Lerp(double a, double b, double t) => a + (b - a) * t;

Console.CancelKeyPress += (_, e) =>
{
	e.Cancel = true;
	cts.Cancel();
};

while (!cts.IsCancellationRequested)
{
	var now = stopwatch.Elapsed.TotalSeconds;
	var dt = now - lastTime;
	lastTime = now;

	var (w, h) = driver.GetDisplaySize();
	w = Math.Max(1, w);
	h = Math.Max(1, h);

	if (buffer is null || buffer.Width != w || buffer.Height != h)
	{
		buffer = new CellBuffer(w, h);
		columns = Enumerable.Range(0, w).Select(_ => NewColumn(rng, h)).ToList();
	}

	UpdateColumns(columns, dt, h, rng);
	DrawFrame(buffer!, columns, rng);
	await driver.RenderAsync(buffer!, cts.Token);
}

static Column NewColumn(Random rng, int height)
{
	var head = rng.NextDouble() * height; // start somewhere in view
	var glyphs = Enumerable.Range(0, height).Select(_ => RandomGlyph(rng)).ToArray();
	return new Column(
		HeadY: head,
		Speed: Lerp(MinSpeed, MaxSpeed, rng.NextDouble()),
		Tail: rng.Next(MinTail, MaxTail + 1),
		SkipChance: rng.NextDouble() * 0.12 + 0.03, // some gaps in stream
		Glyphs: glyphs);
}

static void UpdateColumns(List<Column> columns, double dt, int height, Random rng)
{
	for (var i = 0; i < columns.Count; i++)
	{
		var c = columns[i];
		if (c.Glyphs.Length != height)
		{
			c = c.WithGlyphs(ResizeGlyphs(c.Glyphs, height, rng));
		}
		c = c.WithHead(c.HeadY + c.Speed * dt);
		var cutoff = c.HeadY - c.Tail;
		if (cutoff > height + 5)
		{
			columns[i] = NewColumn(rng, height);
			continue;
		}

		// occasionally vary speed/tail to keep streams organic
		if (rng.NextDouble() < 0.01)
		{
			c = c.WithSpeed(Lerp(MinSpeed, MaxSpeed, rng.NextDouble()));
		}
		if (rng.NextDouble() < 0.01)
		{
			c = c.WithTail(rng.Next(MinTail, MaxTail + 1));
		}

		var headInt = (int)Math.Floor(c.HeadY);
		if (headInt >= 0 && headInt < height && rng.NextDouble() < HeadGlyphChangeChance)
		{
			c.Glyphs[headInt] = RandomGlyph(rng);
		}

		columns[i] = c;
	}
}

static void DrawFrame(CellBuffer buffer, List<Column> columns, Random rng)
{
	buffer.Clear();
	buffer.FillBackground(0, 0, buffer.Width, buffer.Height, new RgbaColor(0, 0, 0, 0));

	for (var x = 0; x < Math.Min(buffer.Width, columns.Count); x++)
	{
		var c = columns[x];
		var headInt = (int)Math.Floor(c.HeadY);
		var tailStart = headInt - c.Tail;

		for (var y = tailStart; y <= headInt; y++)
		{
			if (y < 0 || y >= buffer.Height)
				continue;

			if (rng.NextDouble() < c.SkipChance)
				continue; // gaps in the column

			var t = headInt == tailStart ? 0.0 : (double)(y - tailStart) / Math.Max(1, c.Tail);
			var brightness = (int)Lerp(40, 170, 1.0 - t);
			var fg = new RgbaColor((byte)brightness, (byte)brightness, (byte)(brightness / 2));
			// head is brighter and slightly tinted
			if (y == headInt)
				fg = new RgbaColor(180, 255, 180);

			var glyphs = c.Glyphs;
			if (y >= glyphs.Length)
				continue;
			var ch = glyphs[y];
			if (ch == '\0')
			{
				ch = RandomGlyph(rng);
				glyphs[y] = ch;
			}
			buffer.Write(x, y, ch.ToString(), fg: fg, bg: null, style: TextStyle.None);
		}
	}
}

static char[] ResizeGlyphs(char[] source, int height, Random rng)
{
	var arr = new char[height];
	var copy = Math.Min(source.Length, height);
	Array.Copy(source, arr, copy);
	for (var i = copy; i < height; i++)
		arr[i] = RandomGlyph(rng);
	return arr;
}

internal sealed record Column(double HeadY, double Speed, int Tail, double SkipChance, char[] Glyphs)
{
	public Column WithHead(double headY) => this with { HeadY = headY };
	public Column WithSpeed(double speed) => this with { Speed = speed };
	public Column WithTail(int tail) => this with { Tail = tail };
	public Column WithGlyphs(char[] glyphs) => this with { Glyphs = glyphs };
}


// Simple Matrix rain effect rendered to the AnsiTerminal driver.












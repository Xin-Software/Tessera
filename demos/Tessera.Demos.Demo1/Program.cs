using Microsoft.Extensions.DependencyInjection;
using Tessera.Core;
using Tessera.Core.BoxModel;
using Tessera.Core.Diagnostics;
using Tessera.Core.Geometry;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Presentation;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.Canvas;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;
using Tessera.Core.Scheduling.Pipeline;
using Tessera.Core.Scheduling.Pipeline.Stages;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Tessera.Drivers.AnsiTerminal;
using Tessera.Drivers.Abstractions;

// Demo1: a fuller end-to-end demo built via DI.
// Features:
// - FrameLoop + FramePipeline orchestration
// - Deterministic input draining + event routing
// - Update stage driving animation via WantsContinuous
// - Invalidation sink usage (no direct buffer access)

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
	e.Cancel = true;
	cts.Cancel();
};

var services = new ServiceCollection();
services.AddTesseraCore();

// Demo-specific overrides/config
services.AddSingleton<IDiagnosticSink>(NullDiagnosticSink.Instance);
services.AddSingleton(sp => FrameLoopOptions.Hybrid(60) with
{
	DiagnosticSink = sp.GetRequiredService<IDiagnosticSink>(),
	MaxDeltaTime = TimeSpan.FromMilliseconds(100)
});

// Drivers
services.AddSingleton<AnsiTerminalDriver>();
services.AddSingleton<IFramePresenter>(sp => (IFramePresenter)sp.GetRequiredService<AnsiTerminalDriver>());
services.AddSingleton<AnsiInputDriver>();
services.AddSingleton<IInputDriver>(sp => sp.GetRequiredService<AnsiInputDriver>());

// Demo app services
services.AddSingleton<DemoState>();
services.AddSingleton<DemoPainter>();
services.AddSingleton<DemoSceneBuilder>();
services.AddSingleton<IUpdateSource, DemoUpdateSource>();

await using var provider = services.BuildServiceProvider();

var diagnostics = provider.GetRequiredService<IDiagnosticSink>();
var frameLoop = provider.GetRequiredService<FrameLoop>();
var presenter = provider.GetRequiredService<IFramePresenter>();
var inputDriver = provider.GetRequiredService<IInputDriver>();
var queue = provider.GetRequiredService<InputEventQueue>();

// Optional debugging when running under non-ANSI-friendly consoles or CI.
// Set TESSERA_DEMO1_DEBUG=1 to log a text snapshot of the first presented frame.
if (string.Equals(Environment.GetEnvironmentVariable("TESSERA_DEMO1_DEBUG"), "1", StringComparison.OrdinalIgnoreCase))
{
	presenter = new DebugFramePresenter(presenter);
}

await using (presenter as IAsyncDisposable) // AnsiTerminalDriver implements IAsyncDisposable
{
	if (presenter is AnsiTerminalDriver ansi)
		await ansi.InitializeAsync(cts.Token);

	var invalidation = provider.GetRequiredService<InvalidationService>();
	var dispatcher = provider.GetRequiredService<EventDispatcher>();
	var focus = provider.GetRequiredService<KeyFocusService>();

	var (scene, root) = provider.GetRequiredService<DemoSceneBuilder>().Build();
	focus.Set(root);

	// Attach handlers (use IInvalidationSink surface).
	root.AddHandler(new DemoKeyHandler(provider.GetRequiredService<DemoState>(), invalidation, cts, root));
	root.AddHandler(new DemoResizeHandler(provider.GetRequiredService<DemoState>(), invalidation));

	var pipelineState = new PipelineState(root, scene, diagnostics);
	var scheduler = provider.GetRequiredService<FrameScheduler>();

	var pipeline = new FramePipeline(
		state: pipelineState,
		scheduler: scheduler,
		presenter: presenter,
		input: queue,
		dispatcher: dispatcher,
		invalidation: invalidation,
		update: provider.GetRequiredService<UpdateStage>(),
		layout: provider.GetRequiredService<LayoutStage>(),
		render: provider.GetRequiredService<RenderStage>(),
		present: new PresentStage(presenter));

	var wakingSink = new WakingInputEventSink(queue, frameLoop.Control);
	var inputTask = inputDriver.RunAsync(wakingSink, cts.Token).AsTask();

	try
	{
		await frameLoop.RunAsync(pipeline, cts.Token);
	}
	finally
	{
		cts.Cancel();
		try { await inputTask.ConfigureAwait(false); } catch { /* ignore */ }
	}
}

sealed class DebugFramePresenter : IFramePresenter
{
	private readonly IFramePresenter _inner;
	private int _dumped;
	private readonly string _path;

	public DebugFramePresenter(IFramePresenter inner)
	{
		_inner = inner ?? throw new ArgumentNullException(nameof(inner));
		_path = Environment.GetEnvironmentVariable("TESSERA_DEMO1_DEBUG_FILE")
			?? Path.Combine(AppContext.BaseDirectory, "demo1-first-frame.txt");
	}

	public (int Width, int Height) GetDisplaySize() => _inner.GetDisplaySize();

	public async ValueTask PresentAsync(CellBuffer buffer, CancellationToken cancellationToken = default)
	{
		// Dump a small snapshot once, so we can verify rendering even when ANSI output isn't visible.
		if (Interlocked.Exchange(ref _dumped, 1) == 0)
		{
			var hasAnyBg = false;
			var hasAnyGlyph = false;
			for (var y = 0; y < buffer.Height && (!hasAnyBg || !hasAnyGlyph); y++)
			{
				for (var x = 0; x < buffer.Width && (!hasAnyBg || !hasAnyGlyph); x++)
				{
					var c = buffer[x, y];
					hasAnyBg |= c.Background.HasValue && c.Background.Value.A != 0;
					hasAnyGlyph |= c.Rune.Value != ' ';
				}
			}

			var sb = new System.Text.StringBuilder();
			sb.AppendLine($"[Demo1] Presented first frame: {buffer.Width}x{buffer.Height} AnyBg={hasAnyBg} AnyGlyph={hasAnyGlyph}");
			var maxLines = Math.Min(buffer.Height, 24);
			for (var y = 0; y < maxLines; y++)
			{
				for (var x = 0; x < buffer.Width; x++)
				{
					var v = buffer[x, y].Rune.Value;
					sb.Append(v is '\n' or '\r' or '\0' ? ' ' : (char)v);
				}
				sb.AppendLine();
			}

			try
			{
				File.WriteAllText(_path, sb.ToString());
			}
			catch
			{
				// ignore
			}
		}

		await _inner.PresentAsync(buffer, cancellationToken).ConfigureAwait(false);
	}
}

sealed class DemoSceneBuilder
{
	private readonly DemoState _state;
	private readonly DemoPainter _painter;

	public DemoSceneBuilder(DemoState state, DemoPainter painter)
	{
		_state = state;
		_painter = painter;
	}

	public (RenderScene Scene, Node Root) Build()
	{
		var graph = new NodeGraph();
		var root = graph.CreateRenderableNode();

		// Root fills viewport (arranged by LayoutStage).
		root.SetLayoutElement(new FixedSizeElement(new Size(1, 1)), LeafLayout.Instance);

		var border = Border.Uniform(LengthValue.FromCells(1), BorderStyle.Solid, new RgbaColor(70, 80, 95));
		root.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
			Border: border,
			Padding: Padding.Uniform(LengthValue.FromCells(1)))));
		root.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(
			Border: border,
			BackgroundColor: new RgbaColor(10, 10, 12),
			ForegroundColor: new RgbaColor(230, 230, 240),
			TextStyle: TextStyle.None)));

		var commands = new CanvasCommandList();
		root.Set(_state);
		root.Set(new CanvasComponent(commands, _painter));

		var tree = new RenderTree(graph, root);
		var scene = new RenderScene();
		scene.Add(tree);
		return (scene, root);
	}
}

sealed class DemoPainter : ICanvasPainter
{
	public void Paint(in CanvasPaintContext context, CanvasCommandList commands)
	{
		commands.Reset();
		commands.Clear(new RgbaColor(10, 10, 12));

		if (!context.NodeContext.TryGet<DemoState>(out var state))
			return;

		var snap = state.Snapshot();
		var fg = new RgbaColor(230, 230, 240);
		var accent = new RgbaColor(120, 200, 255);
		var warn = new RgbaColor(255, 190, 120);

		commands.Write(0, 0, "Tessera.Demos.Demo1", fg, null, TextStyle.Bold);
		commands.Write(0, 1, "Esc/Q quit | Space toggle animation | Arrows move", accent, null);
		commands.Write(0, 3, $"Animating: {snap.Animating}", snap.Animating ? accent : warn, null);
		commands.Write(0, 4, $"Last key: {snap.LastKey}", fg, null);
		commands.Write(0, 5, $"Events: {snap.EventsProcessed}", fg, null);
		commands.Write(0, 6, $"Last input (UTC): {snap.LastInputAt:HH:mm:ss.fff}", fg, null);
		commands.Write(0, 7, $"Viewport: {context.Width}x{context.Height}", fg, null);
		commands.Write(0, 9, "Moving marker:", accent, null);

		// Draw a moving marker.
		var x = Math.Clamp(snap.MarkerX, 0, Math.Max(0, context.Width - 1));
		var y = Math.Clamp(snap.MarkerY, 0, Math.Max(0, context.Height - 1));
		commands.Write(x, y, "@", new RgbaColor(180, 255, 180), null, TextStyle.Bold);
	}
}

sealed class DemoState : IContextComponent
{
	private readonly object _gate = new();
	public bool Animating { get; private set; } = true;
	public int MarkerX { get; private set; } = 10;
	public int MarkerY { get; private set; } = 12;
	public long EventsProcessed { get; private set; }
	public string LastKey { get; private set; } = "(none)";
	public DateTimeOffset LastInputAt { get; private set; } = DateTimeOffset.UtcNow;

	public void ToggleAnimating() { lock (_gate) Animating = !Animating; }

	public void MoveMarker(int dx, int dy)
	{
		lock (_gate)
		{
			MarkerX += dx;
			MarkerY += dy;
		}
	}

	public void RecordKey(KeyPressEvent ev)
	{
		lock (_gate)
		{
			EventsProcessed++;
			LastKey = $"{ev.Key}{(ev.Char != '\0' ? $" ('{ev.Char}')" : string.Empty)}";
			LastInputAt = DateTimeOffset.UtcNow;
		}
	}

	public SnapshotData Snapshot()
	{
		lock (_gate)
		{
			return new SnapshotData(Animating, MarkerX, MarkerY, EventsProcessed, LastKey, LastInputAt);
		}
	}

	public readonly record struct SnapshotData(
		bool Animating,
		int MarkerX,
		int MarkerY,
		long EventsProcessed,
		string LastKey,
		DateTimeOffset LastInputAt);
}

sealed class DemoUpdateSource : IUpdateSource
{
	private readonly DemoState _state;

	public DemoUpdateSource(DemoState state) => _state = state;

	public ValueTask<bool> UpdateAsync(UpdateContext context, CancellationToken cancellationToken = default)
	{
		var snap = _state.Snapshot();
		if (!snap.Animating)
			return ValueTask.FromResult(false);

		// Drift the marker slowly to show animation without input.
		var dx = context.Time.FrameIndex % 20 == 0 ? 1 : 0;
		var dy = context.Time.FrameIndex % 50 == 0 ? 1 : 0;
		if (dx != 0 || dy != 0)
			_state.MoveMarker(dx, dy);

		context.Invalidation.InvalidateRender(context.Root);
		return ValueTask.FromResult(true);
	}
}

sealed class DemoKeyHandler : IEventHandler<KeyPressEvent>
{
	private readonly DemoState _state;
	private readonly IInvalidationSink _invalidation;
	private readonly CancellationTokenSource _cts;
	private readonly Node _root;

	public DemoKeyHandler(DemoState state, IInvalidationSink invalidation, CancellationTokenSource cts, Node root)
	{
		_state = state;
		_invalidation = invalidation;
		_cts = cts;
		_root = root;
	}

	public ValueTask<EventResult> HandleEventAsync(KeyPressEvent ev, CancellationToken cancellationToken = default)
	{
		_state.RecordKey(ev);

		switch (ev.Key)
		{
			case ConsoleKey.Escape:
			case ConsoleKey.Q:
				_cts.Cancel();
				return ValueTask.FromResult(EventResult.Stop);

			case ConsoleKey.Spacebar:
				_state.ToggleAnimating();
				break;

			case ConsoleKey.LeftArrow:
				_state.MoveMarker(-1, 0);
				break;
			case ConsoleKey.RightArrow:
				_state.MoveMarker(1, 0);
				break;
			case ConsoleKey.UpArrow:
				_state.MoveMarker(0, -1);
				break;
			case ConsoleKey.DownArrow:
				_state.MoveMarker(0, 1);
				break;
		}

		_invalidation.InvalidateRender(_root);
		return ValueTask.FromResult(EventResult.Continue);
	}
}

sealed class DemoResizeHandler : IEventHandler<ResizeEvent>
{
	private readonly DemoState _state;
	private readonly IInvalidationSink _invalidation;

	public DemoResizeHandler(DemoState state, IInvalidationSink invalidation)
	{
		_state = state;
		_invalidation = invalidation;
	}

	public ValueTask<EventResult> HandleEventAsync(ResizeEvent ev, CancellationToken cancellationToken = default)
	{
		// Force a full re-render on resize.
		_invalidation.InvalidateAll();
		return ValueTask.FromResult(EventResult.Continue);
	}
}

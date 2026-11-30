using Tessera.Core.BoxModel;
using Tessera.Core.Geometry;
using Tessera.Core.Interactivity;
using Tessera.Core.Interactivity.Events;
using Tessera.Core.Layout;
using Tessera.Core.Layout.Leaf;
using Tessera.Core.Layout.Linear;
using Tessera.Core.Layout.NodeProperties;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Surface;
using Tessera.Core.Text;
using Tessera.Core.Values;

namespace Tessera.Examples.NativeCounter;

// The same node graph handles input and produces each terminal frame.
public sealed class CounterApp : IEventHandler<KeyPressEvent>
{
    private readonly NodeGraph _graph = new();
    private readonly Node _root;
    private readonly Node _value;
    private readonly Node[] _buttons;
    private readonly KeyFocusService _focus = new();
    private readonly EventDispatcher _dispatcher;
    private readonly UnitConverter _units = new(Array.Empty<IUnitConversion>());
    private readonly PropertyResolver _properties = new(AmbientPropertyContext.Empty);
    private readonly LayoutEngine _layout = new([new LeafLayoutAlgorithm(), new LinearLayoutAlgorithm()]);
    private readonly SceneRenderEngine _renderer = new(new RenderTreeEngine());
    private int _selected;
    private int _count;

    public bool ExitRequested { get; private set; }

    public CounterApp()
    {
        _root = _graph.CreateRenderableNode();
        _root.SetLayoutElement(new BoxElement(), LinearLayout.Simple(Axis.Column));
        var border = Border.Uniform(LengthValue.FromCells(1), color: new RgbaColor(90, 180, 220));
        _root.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
            Border: border,
            Padding: Padding.Uniform(LengthValue.FromCells(1)))));
        _root.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(Border: border)));
        var title = Line("T E S S E R A   /   NATIVE COUNTER");
        var subtitle = Line("A small counter, built with Core.");
        _value = Panel("Value: 0", new RgbaColor(85, 210, 190), new RgbaColor(15, 55, 65));
        _buttons = [Panel("", default, default), Panel("", default, default), Panel("", default, default)];
        var actions = _graph.CreateRenderableNode();
        actions.SetLayoutElement(new BoxElement(), LinearLayout.Simple(Axis.Row));
        for (var i = _buttons.Length - 1; i >= 0; i--)
            actions.AddChild(_buttons[i]);
        var help = Line("Tab / Shift-Tab: select   Enter / Space: activate");
        var exit = Line("Esc: exit");
        _root.AddChild(exit);
        _root.AddChild(help);
        _root.AddChild(actions);
        _root.AddChild(_value);
        _root.AddChild(subtitle);
        _root.AddChild(title);
        foreach (var button in _buttons)
            button.AddHandler(this);
        _dispatcher = new EventDispatcher(_focus);
        Update();
    }

    public ValueTask SendAsync(KeyPressEvent key, CancellationToken cancellationToken = default)
        => _dispatcher.DispatchAsync(key, _root, cancellationToken);

    public ValueTask SendAsync(QueuedEvent input, CancellationToken cancellationToken = default)
        => input.DispatchAsync(_dispatcher, _root, cancellationToken);

    public ValueTask<EventResult> HandleEventAsync(KeyPressEvent key, CancellationToken cancellationToken = default)
    {
        if (key.Key == ConsoleKey.Escape)
            ExitRequested = true;
        else if (key.Key == ConsoleKey.Tab)
            _selected = (_selected + (key.Modifiers.HasFlag(ConsoleModifiers.Shift) ? 2 : 1)) % 3;
        else if (key.Key is ConsoleKey.Enter or ConsoleKey.Spacebar)
            _count = _selected switch { 0 => _count + 1, 1 => _count - 1, _ => 0 };
        Update();
        return ValueTask.FromResult(EventResult.Stop);
    }

    public CellBuffer Render(int width, int height)
    {
        var bounds = new Rectangle(0, 0, width, height);
        var context = _layout.CreateContext(_units, _properties);
        _layout.ArrangeSubtree(in context, _root, bounds);
        var renderContext = new RenderContext(bounds, bounds, _units, _properties);
        var scene = new RenderScene();
        scene.Add(new RenderTree(_graph, _root));
        return _renderer.Render(scene, in renderContext);
    }

    private Node Line(string text)
    {
        var node = _graph.CreateRenderableNode();
        node.SetLayoutElement(new FixedSizeElement(new Size(60, 1)), LeafLayout.Instance);
        node.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(
            ForegroundColor: new RgbaColor(255, 255, 255))));
        node.Set(new TextContentComponent(text));
        return node;
    }

    private Node Panel(string text, RgbaColor accent, RgbaColor background)
    {
        var node = _graph.CreateRenderableNode();
        node.SetLayoutElement(new BoxElement(), LinearLayout.Simple(Axis.Column));
        var border = Border.Uniform(LengthValue.FromCells(1), color: accent);
        node.Set(PropertySet<LayoutProps, LayoutPropsPatch>.FromPatch(new LayoutPropsPatch(
            Border: border,
            Padding: Padding.FromSides(LengthValue.FromCells(0), LengthValue.FromCells(1),
                LengthValue.FromCells(0), LengthValue.FromCells(1)))));
        node.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(
            Border: border, BackgroundColor: background,
            ForegroundColor: new RgbaColor(245, 250, 255), TextStyle: TextStyle.Bold)));
        var label = _graph.CreateRenderableNode();
        label.SetLayoutElement(new FixedSizeElement(new Size(11, 1)), LeafLayout.Instance);
        label.Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(
            ForegroundColor: new RgbaColor(245, 250, 255), TextStyle: TextStyle.Bold)));
        label.Set(new TextContentComponent(text));
        node.AddChild(label);
        return node;
    }

    private void Update()
    {
        _value.Children.First().Set(new TextContentComponent($"Value: {_count}"));
        string[] names = ["Increment", "Decrement", "Reset"];
        for (var i = 0; i < names.Length; i++)
        {
            _buttons[i].Children.First().Set(new TextContentComponent($"{(i == _selected ? '>' : ' ')} {names[i]}"));
            var selected = i == _selected;
            var color = selected ? new RgbaColor(255, 205, 100) : new RgbaColor(95, 145, 175);
            var border = Border.Uniform(LengthValue.FromCells(1), color: color);
            _buttons[i].Set(PropertySet<RenderProps, RenderPropsPatch>.FromPatch(new RenderPropsPatch(
                Border: border,
                BackgroundColor: selected ? new RgbaColor(100, 65, 25) : new RgbaColor(25, 45, 65),
                ForegroundColor: new RgbaColor(245, 250, 255), TextStyle: TextStyle.Bold)));
        }
        _focus.Set(_buttons[_selected]);
    }
}

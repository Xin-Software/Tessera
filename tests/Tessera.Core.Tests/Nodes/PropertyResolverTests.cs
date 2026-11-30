using Tessera.Core.BoxModel;
using Tessera.Core.Nodes;
using Tessera.Core.Rendering.NodeProperties;
using Tessera.Core.Text;
using Tessera.Core.Values;
using Xunit;

namespace Tessera.Core.Tests.Nodes;

public sealed class PropertyResolverTests
{
    private readonly IPropertyResolver _resolver = new PropertyResolver(AmbientPropertyContext.Empty);

    private sealed class AlwaysCondition : ICondition
    {
        public bool Matches(IPropertyContext context) => true;
    }

    private sealed class SelectedCondition : ICondition
    {
        public bool Matches(IPropertyContext context)
            => context.TryGet(out SelectedState state) && state.Selected;
    }

    private readonly record struct SelectedState(bool Selected);

    private static RenderProps MakeProps(byte r, byte g, byte b)
        => new(Border.None, new RgbaColor(r, g, b), new RgbaColor(0, 0, 0), TextStyle.None);

    private static RenderPropsPatch MakePatch(byte r, byte g, byte b)
        => new(BackgroundColor: new RgbaColor(r, g, b));

    [Fact]
    public void Resolve_ReturnsBaseWhenNoRules()
    {
        var graph = new NodeGraph();
        var node = graph.Create();
        var baseProps = MakeProps(1, 2, 3);
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(baseProps));

        var resolved = _resolver.Resolve<RenderProps, RenderPropsPatch>(node);

        Assert.NotNull(resolved);
        Assert.Equal(baseProps, resolved);
    }

    [Fact]
    public void Resolve_AppliesNodeRule_WhenConditionMatchesNodeState()
    {
        var graph = new NodeGraph();
        var node = graph.Create();
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(MakeProps(1, 2, 3)));
        node.Set(new SelectedState(true));

        var rules = new PropertyRules<RenderProps, RenderPropsPatch>(new[]
        {
            new PropertyConditionalRule<RenderProps, RenderPropsPatch>(
                Condition: new SelectedCondition(),
                Priority: 0,
                Patch: MakePatch(9, 9, 9))
        });
        node.Set(rules);

        var resolved = _resolver.Resolve<RenderProps, RenderPropsPatch>(node);

        Assert.NotNull(resolved);
        Assert.Equal(MakeProps(9, 9, 9), resolved);
    }

    [Fact]
    public void Resolve_AppliesAmbientRule_WhenNodeLacksState()
    {
        var graph = new NodeGraph();
        var node = graph.Create();
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(MakeProps(1, 2, 3)));

        var rules = new PropertyRules<RenderProps, RenderPropsPatch>(new[]
        {
            new PropertyConditionalRule<RenderProps, RenderPropsPatch>(
                Condition: new SelectedCondition(),
                Priority: 0,
                Patch: MakePatch(5, 5, 5))
        });
        node.Set(rules);

        var ambient = new AmbientPropertyContext(new Dictionary<Type, object>
        {
            { typeof(SelectedState), new SelectedState(true) }
        });
        var resolver = new PropertyResolver(ambient);

        var resolved = resolver.Resolve<RenderProps, RenderPropsPatch>(node);

        Assert.NotNull(resolved);
        Assert.Equal(MakeProps(5, 5, 5), resolved);
    }

    [Fact]
    public void Resolve_AppliesHigherPriorityRuleLast()
    {
        var graph = new NodeGraph();
        var node = graph.Create();
        node.Set(new PropertySet<RenderProps, RenderPropsPatch>(MakeProps(1, 2, 3)));

        var rules = new PropertyRules<RenderProps, RenderPropsPatch>(new[]
        {
            new PropertyConditionalRule<RenderProps, RenderPropsPatch>(
                Condition: new AlwaysCondition(),
                Priority: 0,
                Patch: MakePatch(4, 4, 4)),
            new PropertyConditionalRule<RenderProps, RenderPropsPatch>(
                Condition: new AlwaysCondition(),
                Priority: 10,
                Patch: MakePatch(7, 7, 7))
        });
        node.Set(rules);

        var resolved = _resolver.Resolve<RenderProps, RenderPropsPatch>(node);

        Assert.NotNull(resolved);
        Assert.Equal(MakeProps(7, 7, 7), resolved);
    }

    [Fact]
    public void Resolve_ReturnsNullWhenNoPropertySet()
    {
        var graph = new NodeGraph();
        var node = graph.Create();

        var resolved = _resolver.Resolve<RenderProps, RenderPropsPatch>(node);

        Assert.Null(resolved);
    }
}

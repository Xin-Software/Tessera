using Tessera.Core.Diagnostics;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;
using Tessera.Core.Scheduling;
using Tessera.Core.Scheduling.Invalidation;
using Xunit;

namespace Tessera.Core.Tests.Scheduling;

public sealed class InvalidationServiceTests
{
	private sealed class CollectingSink : IDiagnosticSink
	{
		public List<DiagnosticRecord> Records { get; } = new();

		public void Report(in DiagnosticRecord record) => Records.Add(record);
	}

	private sealed class CallbackSink(Action callback) : IDiagnosticSink
	{
		public void Report(in DiagnosticRecord record) => callback();
	}

	[Fact]
	public void InvalidateRender_WalksUpToNearestValidLayoutAncestor()
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var parent = graph.Create();
		var child = graph.Create();

		root.AddChild(parent);
		parent.AddChild(child);

		parent.Set(new LayoutBoxComponent(
			Bounds: new Rectangle(10, 10, 5, 3),
			ContentBounds: new Rectangle(10, 10, 5, 3)));

		var svc = new InvalidationService();
		var sink = new CollectingSink();

		svc.InvalidateRender(child);
		var snapshot = svc.Drain(root, sink);

		Assert.True(snapshot.RenderRoots.Contains(parent));
		Assert.True(snapshot.DirtyRegion.HasValue);
		Assert.Equal(new Rectangle(10, 10, 5, 3), snapshot.DirtyRegion.Value);
		Assert.Equal(DirtyFlags.Render | DirtyFlags.Present, snapshot.Effects);
		Assert.Empty(sink.Records);
	}

	[Fact]
	public void InvalidateRender_SkipsZeroBoundsAndContinuesWalking()
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var parent = graph.Create();
		var child = graph.Create();

		root.AddChild(parent);
		parent.AddChild(child);

		child.Set(new LayoutBoxComponent(
			Bounds: new Rectangle(0, 0, 0, 0),
			ContentBounds: new Rectangle(0, 0, 0, 0)));
		parent.Set(new LayoutBoxComponent(
			Bounds: new Rectangle(1, 2, 3, 4),
			ContentBounds: new Rectangle(1, 2, 3, 4)));

		var svc = new InvalidationService();
		var sink = new CollectingSink();

		svc.InvalidateRender(child);
		var snapshot = svc.Drain(root, sink);

		Assert.True(snapshot.RenderRoots.Contains(parent));
		Assert.Equal(new Rectangle(1, 2, 3, 4), snapshot.DirtyRegion.Value);
		Assert.Equal(DirtyFlags.Render | DirtyFlags.Present, snapshot.Effects);
		Assert.Empty(sink.Records);
	}

	[Fact]
	public void InvalidateRender_WhenNoValidLayoutExists_LogsAndProducesNoDirty()
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var child = graph.Create();
		root.AddChild(child);

		var svc = new InvalidationService();
		var sink = new CollectingSink();

		svc.InvalidateRender(child);
		var snapshot = svc.Drain(root, sink);

		Assert.Equal(DirtyFlags.None, snapshot.Effects);
		Assert.False(snapshot.DirtyRegion.HasValue);
		Assert.Empty(snapshot.RenderRoots);
		Assert.Single(sink.Records);
		Assert.Equal(DiagnosticSeverity.Warning, sink.Records[0].Severity);
	}

	[Fact]
	public void CoalescesRenderRoots_WhenParentIsAlsoDirty()
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var parent = graph.Create();
		var child = graph.Create();

		root.AddChild(parent);
		parent.AddChild(child);

		parent.Set(new LayoutBoxComponent(
			Bounds: new Rectangle(0, 0, 10, 10),
			ContentBounds: new Rectangle(0, 0, 10, 10)));
		child.Set(new LayoutBoxComponent(
			Bounds: new Rectangle(1, 1, 2, 2),
			ContentBounds: new Rectangle(1, 1, 2, 2)));

		var svc = new InvalidationService();
		var sink = new CollectingSink();

		svc.InvalidateRender(child);
		svc.InvalidateRender(parent);
		var snapshot = svc.Drain(root, sink);

		Assert.Single(snapshot.RenderRoots);
		Assert.True(snapshot.RenderRoots.Contains(parent));
		Assert.Equal(DirtyFlags.Render | DirtyFlags.Present, snapshot.Effects);
		Assert.Empty(sink.Records);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Drain_CoalescesEachKindAndKeepsTheBoundsOfCoveredRenderRequests(bool ancestorFirst)
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var ancestor = graph.Create();
		var child = graph.Create();
		var sibling = graph.Create();
		var dead = graph.Create();
		root.AddChild(ancestor);
		root.AddChild(sibling);
		ancestor.AddChild(child);
		graph.Destroy(dead);

		var ancestorBounds = new Rectangle(1, 1, 2, 2);
		var childBounds = new Rectangle(4, 1, 2, 2);
		var siblingBounds = new Rectangle(7, 3, 2, 2);
		ancestor.Set(new LayoutBoxComponent(ancestorBounds, ancestorBounds));
		child.Set(new LayoutBoxComponent(childBounds, childBounds));
		sibling.Set(new LayoutBoxComponent(siblingBounds, siblingBounds));

		var service = new InvalidationService();
		service.InvalidateRender(ancestorFirst ? ancestor : child);
		service.InvalidateRender(ancestorFirst ? child : ancestor);
		service.InvalidateRender(child);
		service.InvalidateRender(sibling);
		service.InvalidateLayout(child);
		service.InvalidateLayout(sibling);
		service.InvalidateLayout(child);
		service.InvalidateLayout(dead);

		var sink = new CollectingSink();
		var snapshot = service.Drain(root, sink);

		Assert.True(snapshot.RenderRoots.SetEquals([ancestor, sibling]));
		Assert.True(snapshot.LayoutRoots.SetEquals([child, sibling]));
		Assert.Equal(new Rectangle(1, 1, 8, 4), snapshot.DirtyRegion.Value);
		Assert.Equal(DirtyFlags.Layout | DirtyFlags.Render | DirtyFlags.Present, snapshot.Effects);
		var warning = Assert.Single(sink.Records);
		Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
		Assert.Contains("dead node", warning.Message);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Drain_KeepsEarlierRootsUntilALaterRequestCoversThem(bool invalidateAncestorAgain)
	{
		var graph = new NodeGraph();
		var root = graph.Create();
		var ancestor = graph.Create();
		var covered = graph.Create();
		var sibling = graph.Create();
		var later = graph.Create();
		var dead = graph.Create();
		root.AddChild(ancestor);
		root.AddChild(sibling);
		root.AddChild(later);
		ancestor.AddChild(covered);
		graph.Destroy(dead);

		var service = new InvalidationService();
		service.InvalidateLayout(ancestor);
		service.InvalidateLayout(covered);
		service.InvalidateLayout(sibling);
		service.InvalidateLayout(dead);
		if (invalidateAncestorAgain)
			service.InvalidateLayout(ancestor);
		service.InvalidateLayout(later);
		var sink = new CallbackSink(() =>
		{
			covered.DetachFromParent();
			ancestor.AddChild(sibling);
		});

		var snapshot = service.Drain(root, sink);

		Node[] expected = invalidateAncestorAgain ? [ancestor, later] : [ancestor, sibling, later];
		Assert.True(snapshot.LayoutRoots.SetEquals(expected));
	}
}

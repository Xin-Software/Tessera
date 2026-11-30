using System.Collections.Concurrent;
using Tessera.Core.Diagnostics;
using Tessera.Core.Geometry;
using Tessera.Core.Layout;
using Tessera.Core.Nodes;

namespace Tessera.Core.Scheduling.Invalidation;

public sealed class InvalidationService : IInvalidationSink
{
	private readonly ConcurrentQueue<InvalidationRequest> _queue = new();

	public void InvalidateLayout(Node node)
		=> _queue.Enqueue(new InvalidationRequest(InvalidationKind.Layout, node));

	public void InvalidateRender(Node node)
		=> _queue.Enqueue(new InvalidationRequest(InvalidationKind.Render, node));

	public void InvalidatePresent(Node node)
		=> _queue.Enqueue(new InvalidationRequest(InvalidationKind.Present, node));

	public void InvalidateAll()
		=> _queue.Enqueue(new InvalidationRequest(InvalidationKind.All, default));

	public InvalidationSnapshot Drain(Node root, IDiagnosticSink? diagnostics)
	{
		var roots = new RootCollector(diagnostics);
		var (effects, dirtyRegion) = DrainEffects(root, diagnostics is null ? null : roots, roots);
		roots.Complete();
		return new InvalidationSnapshot(effects, roots.LayoutRoots, roots.RenderRoots, dirtyRegion);
	}

	internal (DirtyFlags Effects, Optional<Rectangle> DirtyRegion) DrainEffects(Node root, IDiagnosticSink? diagnostics)
		=> DrainEffects(root, diagnostics, roots: null);

	private (DirtyFlags Effects, Optional<Rectangle> DirtyRegion) DrainEffects(
		Node root,
		IDiagnosticSink? diagnostics,
		RootCollector? roots)
	{
		var effects = DirtyFlags.None;
		Optional<Rectangle> dirtyRegion = Optional<Rectangle>.Unset;

		while (_queue.TryDequeue(out var req))
		{
			switch (req.Kind)
			{
				case InvalidationKind.All:
					effects |= DirtyFlags.Full | DirtyFlags.Layout;
					break;

				case InvalidationKind.Present:
					effects |= DirtyFlags.Present;
					break;

				case InvalidationKind.Layout:
					if (TryNormalizeNode(req.Node, root, diagnostics, out var layoutRoot))
					{
						roots?.AddLayout(layoutRoot);
						effects |= DirtyFlags.Layout;
					}
					break;

				case InvalidationKind.Render:
					if (TryNormalizeNode(req.Node, root, diagnostics, out var requestedNode) &&
						TryResolveValidLayoutAncestor(requestedNode, root, diagnostics, out var renderRoot, out var bounds))
					{
						roots?.AddRender(renderRoot);
						effects |= DirtyFlags.Render;
						dirtyRegion = dirtyRegion.HasValue ? Optional<Rectangle>.From(dirtyRegion.Value.GetUnion(bounds)) : Optional<Rectangle>.From(bounds);
					}
					break;

				default:
					throw new InvalidOperationException($"Unsupported invalidation kind: {req.Kind}");
			}
		}

		return (ExpandEffects(effects), dirtyRegion);
	}

	private static DirtyFlags ExpandEffects(DirtyFlags flags)
	{
		if ((flags & DirtyFlags.Layout) != 0)
			flags |= DirtyFlags.Render;
		if ((flags & DirtyFlags.Render) != 0)
			flags |= DirtyFlags.Present;
		return flags;
	}

	private static bool TryNormalizeNode(Node node, Node root, IDiagnosticSink? diagnostics, out Node normalized)
	{
		if (node.IsNone)
		{
			normalized = default;
			return false;
		}

		if (!node.IsAlive)
		{
			var record = DiagnosticRecord.Create<InvalidationService>(
				DiagnosticSeverity.Warning,
				$"Invalidation requested for dead node. Node={node}");
			diagnostics?.Report(in record);
			normalized = default;
			return false;
		}

		// If the caller passes a node from a different world than root, ignore.
		// Node equality includes world identity; but we can only compare by attempting a safe parent walk.
		// Fast-path: if root is none/alive mismatch, just accept node.
		if (!root.IsNone && root.IsAlive && !ReferenceEquals(root.World, node.World))
		{
			var record = DiagnosticRecord.Create<InvalidationService>(
				DiagnosticSeverity.Warning,
				$"Invalidation requested for node from different NodeWorld. Node={node} Root={root}");
			diagnostics?.Report(in record);
			normalized = default;
			return false;
		}

		normalized = node;
		return true;
	}

	private static bool TryResolveValidLayoutAncestor(
		Node node,
		Node root,
		IDiagnosticSink? diagnostics,
		out Node renderRoot,
		out Rectangle bounds)
	{
		for (var current = node; !current.IsNone; current = current.Parent)
		{
			if (!current.IsAlive)
				break;

			if (current.TryGet<LayoutBoxComponent>(out var layoutBox))
			{
				var b = layoutBox.Bounds;
				if (b.Width > 0 && b.Height > 0)
				{
					renderRoot = current;
					bounds = b;
					return true;
				}
			}

			if (!root.IsNone && current == root)
				break;
		}

		var record = DiagnosticRecord.Create<InvalidationService>(
			DiagnosticSeverity.Warning,
			$"InvalidateRender had no effect because no ancestor had a valid layout box (non-zero bounds). Node={node}");
		diagnostics?.Report(in record);

		renderRoot = default;
		bounds = default;
		return false;
	}

	private static void RemoveCoveredCandidates(HashSet<Node> candidates, HashSet<Node>? roots = null)
	{
		List<Node>? covered = null;
		foreach (var candidate in candidates)
		{
			if (candidate.IsAlive && HasCandidateAncestor(candidate, candidates, roots))
				(covered ??= []).Add(candidate);
		}

		if (covered is null)
			return;

		foreach (var candidate in covered)
			candidates.Remove(candidate);
	}

	private static bool HasCandidateAncestor(Node candidate, HashSet<Node> candidates, HashSet<Node>? roots = null)
	{
		for (var parent = candidate.Parent; parent.IsAlive; parent = parent.Parent)
		{
			if (candidates.Contains(parent) || roots?.Contains(parent) == true)
				return true;
		}

		return false;
	}

	private sealed class RootCollector(IDiagnosticSink? diagnostics) : IDiagnosticSink
	{
		private bool _hasReported;
		private HashSet<Node>? _layoutCandidates;
		private HashSet<Node>? _renderCandidates;

		public HashSet<Node> LayoutRoots { get; } = [];
		public HashSet<Node> RenderRoots { get; } = [];

		public void AddLayout(Node candidate)
			=> (_hasReported ? _layoutCandidates ??= [] : LayoutRoots).Add(candidate);

		public void AddRender(Node candidate)
			=> (_hasReported ? _renderCandidates ??= [] : RenderRoots).Add(candidate);

		public void Complete()
		{
			if (_hasReported)
			{
				MergeCandidates(LayoutRoots, _layoutCandidates);
				MergeCandidates(RenderRoots, _renderCandidates);
			}
			else
			{
				RemoveCoveredCandidates(LayoutRoots);
				RemoveCoveredCandidates(RenderRoots);
			}
		}

		public void Report(in DiagnosticRecord record)
		{
			// The sink can change ancestry. Resolve pending roots before each callback.
			Complete();
			_hasReported = true;
			diagnostics?.Report(in record);
		}

		private static void MergeCandidates(HashSet<Node> roots, HashSet<Node>? candidates)
		{
			if (candidates is null || candidates.Count == 0)
				return;

			RemoveCoveredCandidates(candidates, roots);
			// Only a request in this batch can replace a root retained before the callback.
			if (candidates.Count > 0 && roots.Count > 0)
				roots.RemoveWhere(root => HasCandidateAncestor(root, candidates));
			roots.UnionWith(candidates);
			candidates.Clear();
		}
	}
}

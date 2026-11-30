namespace Tessera.Core.Scheduling;

public sealed class DirtyState
{
	public DirtyFlags Flags { get; private set; }

	public bool IsDirty => Flags != DirtyFlags.None;

	public void Invalidate(DirtyFlags flags)
	{
		Flags |= Expand(flags);
	}

	public DirtyFlags Consume()
	{
		var current = Flags;
		Flags = DirtyFlags.None;
		return current;
	}

	private static DirtyFlags Expand(DirtyFlags flags)
	{
		// Enforce implications:
		// Layout -> Render -> Present
		if ((flags & DirtyFlags.Layout) != 0)
			flags |= DirtyFlags.Render;
		if ((flags & DirtyFlags.Render) != 0)
			flags |= DirtyFlags.Present;
		return flags;
	}
}

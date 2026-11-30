namespace Tessera.Core.Scheduling;

[Flags]
public enum DirtyFlags
{
	None = 0,
	Layout = 1 << 0,
	Render = 1 << 1,
	Present = 1 << 2,
	Full = 1 << 3
}

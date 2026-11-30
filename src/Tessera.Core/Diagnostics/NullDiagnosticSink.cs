namespace Tessera.Core.Diagnostics;

public sealed class NullDiagnosticSink : IDiagnosticSink
{
	public static NullDiagnosticSink Instance { get; } = new();

	private NullDiagnosticSink() { }

	public void Report(in DiagnosticRecord record) { }
}

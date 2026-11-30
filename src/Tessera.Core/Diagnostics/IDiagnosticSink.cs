namespace Tessera.Core.Diagnostics;

public interface IDiagnosticSink
{
	void Report(in DiagnosticRecord record);
}

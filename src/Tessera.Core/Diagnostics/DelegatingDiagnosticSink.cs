namespace Tessera.Core.Diagnostics;

public sealed class DelegatingDiagnosticSink : IDiagnosticSink
{
	private readonly Action<DiagnosticRecord> _write;

	public DelegatingDiagnosticSink(Action<DiagnosticRecord> write)
	{
		_write = write ?? throw new ArgumentNullException(nameof(write));
	}

	public void Report(in DiagnosticRecord record)
	{
		_write(record);
	}
}

namespace Tessera.Core.Diagnostics;

public readonly record struct DiagnosticRecord(
	DiagnosticSeverity Severity,
	Type OriginatingType,
	string Message)
{
	public override string ToString()
		=> $"{Severity}: {OriginatingType.Name}: {Message}";

	public static DiagnosticRecord Create<TOriginating>(DiagnosticSeverity severity, string message)
		=> new(severity, typeof(TOriginating), message);
}

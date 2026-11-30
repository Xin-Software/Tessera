using System.Globalization;

namespace Tessera.Core.Diagnostics;

/// <summary>
/// Diagnostic sink that appends diagnostic records to a file.
/// Intended for debugging in environments where console output is not reliable.
/// </summary>
public sealed class FileDiagnosticSink : IDiagnosticSink, IDisposable
{
	private readonly string _path;
	private readonly object _gate = new();
	private StreamWriter? _writer;

	public FileDiagnosticSink(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
			throw new ArgumentException("Path cannot be null or empty.", nameof(path));

		_path = path;
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)) ?? ".");
		_writer = new StreamWriter(File.Open(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
		{
			AutoFlush = true
		};
	}

	public void Report(in DiagnosticRecord record)
	{
		var timestamp = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
		var line = $"[{timestamp}] {record.Severity}: {record.OriginatingType.Name}: {record.Message}";

		lock (_gate)
		{
			_writer?.WriteLine(line);
		}
	}

	public void Dispose()
	{
		lock (_gate)
		{
			_writer?.Dispose();
			_writer = null;
		}
	}

	public static FileDiagnosticSink FromEnvironment(
		string envVar = "TESSERA_DIAGNOSTICS_FILE",
		string defaultFileName = "tessera-diagnostics.log")
	{
		var path = Environment.GetEnvironmentVariable(envVar);
		if (string.IsNullOrWhiteSpace(path))
			path = Path.Combine(AppContext.BaseDirectory, defaultFileName);

		return new FileDiagnosticSink(path);
	}
}

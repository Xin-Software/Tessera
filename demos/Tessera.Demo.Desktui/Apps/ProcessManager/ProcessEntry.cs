using System.ComponentModel;
using System.Diagnostics;

namespace Tessera.Demo.Desktui.Apps.ProcessManager;

internal sealed record ProcessEntry(int Id, string Name, long Bytes, DateTime? Started)
{
    public bool CanStop => Started.HasValue && Id > 1 && Id != Environment.ProcessId;
    public string Memory => $"{Bytes / 1048576d:N1} MiB";

    public static List<ProcessEntry> Snapshot()
    {
        var entries = new List<ProcessEntry>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    var name = process.ProcessName;
                    var memory = process.WorkingSet64;
                    DateTime? start = null;
                    try { start = process.StartTime.ToUniversalTime(); }
                    catch (Exception ex) when (Unavailable(ex)) { }
                    entries.Add(new(process.Id, name, memory, start));
                }
                catch (Exception ex) when (Unavailable(ex)) { } // Exited or inaccessible during enumeration.
            }
        }
        return entries.OrderByDescending(p => p.Bytes).ThenBy(p => p.Id).ToList();
    }

    public string Stop()
    {
        if (!CanStop) return "This process cannot be stopped here.";
        try
        {
            using var process = Process.GetProcessById(Id);
            if (process.StartTime.ToUniversalTime() != Started || process.ProcessName != Name)
                return $"PID {Id} has changed since the snapshot.";
            process.Kill();
            return $"Sent a force-stop request to {Name} (PID {Id}).";
        }
        catch (Exception ex) when (Unavailable(ex) || ex is ArgumentException) { return ex.Message; }
    }

    private static bool Unavailable(Exception ex) =>
        ex is InvalidOperationException or Win32Exception or UnauthorizedAccessException or NotSupportedException or IOException;
}

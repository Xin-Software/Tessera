using Tessera.Desktui;
using System.ComponentModel;

namespace Tessera.Demo.Desktui.Apps.TextEditor;

internal enum EditorPrompt { None, Name, Discard }

internal sealed class NotepadState : AppRuntime
{
    public TextBuffer Buffer { get; } = new();
    private NotepadFile? _file;
    private string _saved = "";
    private string? _pendingPath;
    public string? Path => _file?.Path;
    public bool Dirty => Buffer.Text != _saved;
    private bool _busy;
    public override bool Busy => _busy;
    public override string? QuitWarning => Dirty ? $"Notepad · {System.IO.Path.GetFileName(Path) ?? "Untitled"}" : null;
    public EditorPrompt Prompt { get; set; }
    public string Status { get; set; } = "";
    public string Destination { get; set; } = "";
    public string NextDocument => _pendingPath is null ? "a new document" : System.IO.Path.GetFileName(_pendingPath);
    public event Action? Changed;
    public void Notify() => Changed?.Invoke();

    public async Task RequestDocumentAsync(string? path)
    {
        if (Busy) return;
        if (path is not null && path == Path && Dirty) { Prompt = EditorPrompt.None; Notify(); return; }
        _pendingPath = path;
        if (Dirty) { Prompt = EditorPrompt.Discard; Notify(); return; }
        await OpenPendingAsync();
    }

    public async Task OpenPendingAsync()
    {
        if (Busy) return;
        await RunAsync(async () =>
        {
            var loaded = _pendingPath is null ? (File: (NotepadFile?)null, Text: "") :
                await NotepadFile.OpenAsync(_pendingPath);
            _file = loaded.File;
            _saved = loaded.Text;
            Buffer.Reset(_saved);
            Status = "";
        });
    }

    public void AskName()
    {
        if (Busy) return;
        Destination = "";
        Prompt = EditorPrompt.Name;
        Status = "";
        Notify();
    }

    public async Task SaveAsync(string directory, bool chooseName = false)
    {
        if (Busy) return;
        if (!chooseName && _file is null) { AskName(); return; }
        await RunAsync(async () =>
        {
            if (chooseName && string.IsNullOrWhiteSpace(Destination)) throw new IOException("Enter a file name.");
            string folder = Path is null ? directory : System.IO.Path.GetDirectoryName(Path)!;
            string path = chooseName ? System.IO.Path.GetFullPath(Destination, folder) : _file!.Path;
            string snapshot = Buffer.Text;
            _file = await NotepadFile.SaveAsync(path, _file, snapshot);
            _saved = snapshot;
            Status = "Saved.";
        }, chooseName ? EditorPrompt.Name : EditorPrompt.None);
    }

    private async Task RunAsync(Func<Task> action, EditorPrompt onError = EditorPrompt.None)
    {
        _busy = true;
        Prompt = EditorPrompt.None;
        Status = "Working…";
        Notify();
        try { await action(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException or NotSupportedException or Win32Exception)
        {
            Status = ex.Message;
            Prompt = onError;
        }
        finally { _busy = false; Notify(); }
    }

    public override ValueTask<bool> HandleKeyAsync(Desktop desktop, AppWindow window, Tessera.Core.Interactivity.Events.KeyPressEvent key, CancellationToken token)
    {
        if (key.Key != ConsoleKey.Escape || Prompt == EditorPrompt.None) return ValueTask.FromResult(false);
        Cancel();
        return ValueTask.FromResult(true);
    }

    public void Cancel()
    {
        Prompt = EditorPrompt.None;
        Status = "";
        Notify();
    }
}

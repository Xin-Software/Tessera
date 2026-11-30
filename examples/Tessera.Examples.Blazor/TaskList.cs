namespace Tessera.Examples.Blazor;

public sealed class TaskList
{
    public List<Entry> Items { get; } = [new("Try the checkbox")];
    public int CompletedCount => Items.Count(item => item.Done);

    public sealed class Entry(string title)
    {
        public string Title { get; } = title;
        public bool Done { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<string> Tags { get; set; } = new();
}

public class TodoNote : Note
{
    public bool IsDone { get; set; }
    public DateTime? DueDate { get; set; }
}

public class TextNote : Note
{
    public string Content { get; set; } = "";
}

public class ChecklistItem
{
    public string Text { get; set; } = "";
    public bool IsChecked { get; set; }
}

public class ChecklistNote : Note
{
    public List<ChecklistItem> Items { get; set; } = new();
}

public class MeetingNote : Note
{
    public DateTime StartAt { get; set; }
    public List<string> Attendees { get; set; } = new();
}

public class NoteService
{
    private readonly List<Note> _items = new();
    private readonly Dictionary<Guid, Note> _byId = new();

    public void Add(Note note) { _items.Add(note); _byId[note.Id] = note; }
    public Note? GetById(Guid id) => _byId.TryGetValue(id, out var n) ? n : null;
    public IReadOnlyList<Note> GetAll() => _items.AsReadOnly();

    public TodoNote AddTodo(string title, DateTime? dueDate = null)
    { var n = new TodoNote { Title = title, DueDate = dueDate }; Add(n); return n; }

    public TextNote AddText(string title, string content)
    { var n = new TextNote { Title = title, Content = content }; Add(n); return n; }

    public ChecklistNote AddChecklist(string title, params string[] items)
    { var n = new ChecklistNote { Title = title, Items = items.Select(t => new ChecklistItem { Text = t }).ToList() }; Add(n); return n; }

    public MeetingNote AddMeeting(string title, DateTime startAt, params string[] attendees)
    { var n = new MeetingNote { Title = title, StartAt = startAt, Attendees = attendees.ToList() }; Add(n); return n; }

    public IEnumerable<TodoNote> GetOverdueTodos(DateTime nowUtc) =>
        _items.OfType<TodoNote>().Where(t => t.DueDate.HasValue && !t.IsDone && t.DueDate.Value.ToUniversalTime() < nowUtc);

    public bool MarkDone(Guid id)
    { var t = _items.OfType<TodoNote>().FirstOrDefault(x => x.Id == id); if (t == null) return false; t.IsDone = true; return true; }

    public bool ToggleChecklistItem(Guid checklistId, int index)
    {
        var cl = GetById(checklistId) as ChecklistNote;
        if (cl == null || index < 0 || index >= cl.Items.Count) return false;
        cl.Items[index].IsChecked = !cl.Items[index].IsChecked;
        return true;
    }

    public void AddTag(Guid id, string tag)
    { var n = GetById(id); if (n == null) return; if (!n.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase))) n.Tags.Add(tag); }

    public IEnumerable<Note> SearchByTitle(string fragment) =>
        _items.Where(n => n.Title.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);

    public IEnumerable<Note> FilterByTag(string tag) =>
        _items.Where(n => n.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)));

    public bool Remove(Guid id)
    { var n = GetById(id); return n != null && _items.Remove(n) && _byId.Remove(id); }
}

public class NoteStatsService
{
    private readonly NoteService _notes;
    public NoteStatsService(NoteService notes) { _notes = notes; }

    public int CountAll() => _notes.GetAll().Count;
    public int CountByType<T>() where T : Note => _notes.GetAll().Count(n => n is T);
    public int CountByTag(string tag) => _notes.GetAll().Count(n => n.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)));
}

public static class Program
{
    public static void Main()
    {
        var svc = new NoteService();
        var stats = new NoteStatsService(svc);

        var idea = svc.AddText("Ідея", "Мінімальний прототип");
        var todo = svc.AddTodo("Здати лабораторну", DateTime.UtcNow.AddHours(-1));
        var list = svc.AddChecklist("Купити", "Молоко", "Хліб", "Яйця");
        var meet = svc.AddMeeting("Стендап", DateTime.UtcNow.AddHours(2), "Ivan", "Oksana");

        svc.AddTag(idea.Id, "uni");
        svc.AddTag(todo.Id, "uni");
        svc.ToggleChecklistItem(list.Id, 1);

        foreach (var n in svc.GetAll())
            Console.WriteLine($"{n.GetType().Name}: {n.Title}");

        foreach (var o in svc.GetOverdueTodos(DateTime.UtcNow))
            Console.WriteLine($"Overdue: {o.Title} до {o.DueDate:yyyy-MM-dd HH:mm}");

        Console.WriteLine($"Notes total: {stats.CountAll()}");
        Console.WriteLine($"Todos: {stats.CountByType<TodoNote>()}");
        Console.WriteLine($"Tagged 'uni': {stats.CountByTag("uni")}");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TodoNote : Note
{
    public bool IsDone { get; set; }
    public DateTime? DueDate { get; set; }
}

public class NoteService
{
    private readonly List<Note> _items = new();

    public void Add(Note note) => _items.Add(note);

    public TodoNote AddTodo(string title, DateTime? dueDate = null)
    {
        var todo = new TodoNote { Title = title, DueDate = dueDate, IsDone = false };
        _items.Add(todo);
        return todo;
    }

    public Note? GetById(Guid id) => _items.FirstOrDefault(n => n.Id == id);

    public IReadOnlyList<Note> GetAll() => _items.AsReadOnly();

    public IEnumerable<TodoNote> GetOverdueTodos(DateTime nowUtc) =>
        _items.OfType<TodoNote>().Where(t => t.DueDate.HasValue && !t.IsDone && t.DueDate.Value.ToUniversalTime() < nowUtc);

    public bool MarkDone(Guid id)
    {
        var todo = _items.OfType<TodoNote>().FirstOrDefault(t => t.Id == id);
        if (todo == null) return false;
        todo.IsDone = true;
        return true;
    }

    public bool Remove(Guid id)
    {
        var note = _items.FirstOrDefault(n => n.Id == id);
        return note != null && _items.Remove(note);
    }
}

public class Program
{
    public static void Main()
    {
        var service = new NoteService();

        var idea = new Note { Title = "Швидка ідея" };
        service.Add(idea);

        var todo = service.AddTodo("Здати лабораторну", DateTime.UtcNow.AddDays(-1));

        foreach (var n in service.GetAll())
            Console.WriteLine($"{n.Title} ({n.GetType().Name})");

        foreach (var od in service.GetOverdueTodos(DateTime.UtcNow))
            Console.WriteLine($"{od.Title} до {od.DueDate:yyyy-MM-dd HH:mm}");
    }
}

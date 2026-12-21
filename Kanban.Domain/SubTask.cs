namespace Kanban.Domain;

public class SubTask
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; }
    public int Position { get; internal set; }
    public bool IsCompleted { get; private set; }
    public SubTask(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Sub task title cannot be empty, null or whitespace");
        
        Title = title;
    }

    internal void Check()
    {
        IsCompleted = true;
    }

    internal void Uncheck()
    {
        IsCompleted = false;
    }
}
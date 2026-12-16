namespace Kanban.Domain;

public class SubTask
{
    public string Title { get; private set; }
    public bool IsCompleted { get; private set; }
    public SubTask(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Sub task title cannot be empty, null or whitespace");
        
        Title = title;
    }
}
namespace Kanban.Domain;

public class SubTask
{
    public string Title { get; private set; }
    public bool IsCompleted { get; private set; }
    public SubTask(string title)
    {
        Title = title;
    }
}
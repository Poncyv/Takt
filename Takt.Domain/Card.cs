namespace Takt.Domain;

public class Card
{
    private readonly List<Card> _blockers = new();
    private readonly List<SubTask> _subTasks = new();
    
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = String.Empty;
    public Priority Priority { get; private set; } = Priority.Normal;
    public DateOnly? LimitDate { get; private set; } = null;
    public bool IsDone { get; private set; }
    public bool IsBlocked => _blockers.Any(x => !x.IsDone);
    
    public IReadOnlyList<Card> Blockers => _blockers;
    public IReadOnlyList<SubTask> SubTasks => _subTasks;
    
    private Card() {}

    public Card(string title)
    {
        if (String.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Card title cannot be null or whitespace");
        
        Title = title;
    }
    
    private bool DependsOn(Card card) => _blockers.Any(c => c == card || c.DependsOn(card));
    
    private SubTask FindSubTask(Guid id)
    {
        var subTask = _subTasks.FirstOrDefault(x => x.Id == id);
        
        if (subTask is null)
            throw new KeyNotFoundException("Sub task not found");

        return subTask;
    }

    private void EnsureSubTasksCanBeModified()
    {
        if (IsDone)
            throw new InvalidOperationException("The sub tasks of a completed card can't be modified");
    }
    
    public void MarkAsDone() => IsDone = true;
    public void Reopen() => IsDone = false;
    public void RemoveBlocker(Card blocker) => _blockers.Remove(blocker);

    public void BlockedBy(Card blocker)
    {
        if (blocker == this)
            throw new InvalidOperationException("Cannot block itself");
        
        if (_blockers.Contains(blocker))
            throw new InvalidOperationException("Blocker already on the list");

        if (blocker.DependsOn(this))
            throw new InvalidOperationException("The blocker already depends on this card");
        
        _blockers.Add(blocker);
    }
    
    public void ChangePriority(Priority priority)
    {
        if (!Enum.IsDefined(priority))
            throw new ArgumentException("Invalid priority");
        
        Priority = priority;
    }

    public void ChangeLimitDate(DateOnly? limitDate, DateOnly today)
    {
        if (limitDate is not null && limitDate < today)
            throw new ArgumentException("A limit date cannot be in the past");
        
        LimitDate = limitDate;
    }
    
    public bool IsOverdue(DateOnly today)
    {
        if (LimitDate is null)
            return false;
        
        if (IsDone)
            return false;

        if (LimitDate < today)
            return true;
        
        return false;
    }

    public void AddSubTask(string title)
    {
        EnsureSubTasksCanBeModified();
        
        var subTask = new SubTask(title)
        {
            Position = _subTasks.Count == 0 ? 0 : _subTasks.Max(x => x.Position) + 1,
        };
            
        _subTasks.Add(subTask);
    }
    
    public void CheckSubTask(Guid id)
    {
        EnsureSubTasksCanBeModified();
        
        var subTask = FindSubTask(id);
        
        subTask.Check();
    }

    public void UncheckSubTask(Guid id)
    {
        EnsureSubTasksCanBeModified();
        
        var subTask = FindSubTask(id);
        
        subTask.Uncheck();
    }

    public void RemoveSubTask(Guid id)
    {
        EnsureSubTasksCanBeModified();
        
        var subTask = FindSubTask(id);

        _subTasks.Remove(subTask);
    }
}
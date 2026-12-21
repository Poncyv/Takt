namespace Kanban.Domain;

public class Board
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = String.Empty;

    private readonly List<Column> _columns = new();
    public IReadOnlyList<Column> Columns => _columns;
    
    private bool HasColumns =>  _columns.Count > 0;
    private Board() {}
    public Board(string title, string[] columns)
    {
        if (String.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be null or whitespace", nameof(title));
        
        Title = title;

        for (var i = 0; i < columns.Length; i++)
            _columns.Add(new Column(columns[i], i));
    }
    
    public void AddCard(Card card)
    {
        if (!HasColumns)
            throw new InvalidOperationException("Cannot add a card to an empty board");
        
        _columns[0].Add(card);
    }

    public void MoveCard(Card card, string destination)
    {
        var destinationColumn = _columns.SingleOrDefault(c => c.Title == destination) ?? throw new InvalidOperationException($"Column '{destination}' not found");
        
        if (card.IsBlocked && (destination == "In Progress" || destinationColumn == _columns.Last()))
            throw new InvalidOperationException("Cannot move a card who has blockers");
        
        if (card.SubTasks.Any(s => !s.IsCompleted) && destinationColumn == _columns.Last())
            throw new InvalidOperationException("Cannot complete a card with unchecked sub tasks");
        
        var sourceColumn = ColumnOf(card);
        

        sourceColumn.Remove(card);
        destinationColumn.Add(card);
        
        if (sourceColumn == _columns.Last())
            card.Reopen();

        if (destinationColumn == _columns.Last())
            card.MarkAsDone();
    }

    public void RemoveCard(Card card)
    {
        ColumnOf(card).Remove(card);

        foreach (var c in _columns.SelectMany(c => c.Cards))
            c.RemoveBlocker(card);
    }

    public Column ColumnOf(Card card) =>
        _columns.Single(c => c.Cards.Contains(card));
}
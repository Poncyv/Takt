namespace Takt.Domain;

public class Column
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = String.Empty;
    public int Position { get; private set; }

    private readonly List<Card> _cards = new();
    public IReadOnlyList<Card> Cards => _cards;

    private Column() {}
    public Column(string title, int position)
    { 
        Title = title;
        Position = position;
    }
    
    public void Add(Card card) => _cards.Add(card);
    public void Remove(Card card) => _cards.Remove(card);
}
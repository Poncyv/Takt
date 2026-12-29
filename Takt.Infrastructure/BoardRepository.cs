using Takt.Domain;
using Microsoft.EntityFrameworkCore;

namespace Takt.Infrastructure;

public class BoardRepository
{
    private readonly TaktDbContext _dbContext;
    public BoardRepository(TaktDbContext context) => _dbContext = context;

    public void Save(Board board)
    {
        _dbContext.Boards.Add(board);
        _dbContext.SaveChanges();
    }
    
    public void SaveChanges() => _dbContext.SaveChanges();

    public Board? Load(Guid id)
    {
        var board = _dbContext.Boards
            .Include(b => b.Columns.OrderBy(c => c.Position))
            .ThenInclude(c => c.Cards)
            .SingleOrDefault(b => b.Id == id);

        if (board is null)
            return null;
    
        var cardIds = board.Columns
            .SelectMany(c => c.Cards)
            .Select(c => c.Id)
            .ToList();
        
        _dbContext.Cards
            .Where(c => cardIds.Contains(c.Id))
            .Include(c => c.SubTasks.OrderBy(s => s.Position))
            .Load();

         _dbContext.Cards
             .Where(c => cardIds.Contains(c.Id))
             .Include("_blockers")
             .Load();

        return board;
    }

    public IReadOnlyList<Board> LoadAll() => _dbContext.Boards.OrderBy(b => b.Title).ToList();
}
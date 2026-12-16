using Kanban.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kanban.Infrastructure.Tests;

public class BoardPersistenceTests : DatabaseTestBase
{
    [Fact]
    public void A_saved_board_keeps_its_columns_in_order_with_their_cards()
    {
        var board = new Board("Board", new[] {"Todo", "In Progress", "Done"});
        var a = new Card("A");
        
        board.AddCard(a);

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            context.Boards.Add(board);
            context.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var loaded = context.Boards
                .Include(b => b.Columns.OrderBy(c => c.Position))
                .ThenInclude(c => c.Cards)
                .Single(b => b.Id == board.Id);
            
            Assert.Equal(new[] {"Todo", "In Progress", "Done"}, loaded.Columns.Select(c => c.Title));
            Assert.Contains(loaded.Columns[0].Cards, c => c.Title == "A");
        }
    }

    [Fact]
    public void A_loaded_board_has_ordered_columns_and_blocked_cards()
    {
        var board = new Board("Board", new[] { "Todo", "In Progress", "Done" });
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        board.AddCard(a);
        board.AddCard(b);

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();

            new BoardRepository(context).Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var loaded = new BoardRepository(context).Load(board.Id);
            
            Assert.Equal(new[] {"Todo", "In Progress", "Done"}, loaded.Columns.Select(c => c.Title));
            Assert.True(loaded.Columns[0].Cards.Single(c => c.Title == "B").IsBlocked);
        }
    }
    
    [Fact]
    public void A_card_added_to_a_loaded_board_is_saved()
    {
        var board = new Board("Board", new[] { "Todo", "Done" });
        Guid cardId;

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            new BoardRepository(context).Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card = new Card("A");
            
            cardId = card.Id;

            loaded.AddCard(card);
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var reloaded = new BoardRepository(context).Load(board.Id);

            Assert.Contains(reloaded.Columns[0].Cards, c => c.Id == cardId);
        }
    }

    [Fact]
    public void Loading_an_unknown_board_returns_null()
    {
        using (var context = CreateKanbanDbContext())
        {
            context.Database.Migrate();
            
            var repository = new BoardRepository(context);
            var board = repository.Load(Guid.NewGuid());
            
            Assert.Null(board);
        }
    }
    
    [Fact]
    public void A_blocker_added_to_a_loaded_board_is_saved()
    {
        var board = new Board("Board", new[] { "Todo", "Done" });
        var a = new Card("A");
        var b = new Card("B");
        
        board.AddCard(a);
        board.AddCard(b);

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            new BoardRepository(context).Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id)!;
            var cards = loaded.Columns.SelectMany(c => c.Cards).ToList();

            cards.Single(c => c.Id == b.Id).BlockedBy(cards.Single(c => c.Id == a.Id));
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var reloaded = new BoardRepository(context).Load(board.Id)!;
            var reloadedB = reloaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == b.Id);

            Assert.True(reloadedB.IsBlocked);
        }
    }

    [Fact]
    public void A_removed_card_is_deleted_from_the_database()
    {
        var board = new Board("Board", new[] { "Todo", "Done" });
        var card = new Card("A");
        
        board.AddCard(card);

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            new BoardRepository(context).Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var loadedCard = loaded.Columns.SelectMany(c => c.Cards).Single();
            
            loaded.RemoveCard(loadedCard);
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            Assert.False(context.Cards.Any(c => c.Id == card.Id));
        }
    }

    [Fact]
    public void A_moved_blocked_card_stays_blocked()
    {
        var board = new Board("Board", new[] { "Backlog", "Todo", "Done" });
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        
        board.AddCard(a);
        board.AddCard(b);

        using (var context = CreateKanbanDbContext())
        {
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            new BoardRepository(context).Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card =  loaded.Columns[0].Cards.Single(c => c.Id == b.Id);
            
            loaded.MoveCard(card, "Todo");
            
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == b.Id);
            
            Assert.True(card.IsBlocked);
        }
    }

    [Fact]
    public void All_boards_are_loaded_ordered_by_title()
    {
        var first = new Board("Premier board", new[] { "Todo", "Done" });
        var second = new Board("Second board", new[] { "Todo", "Done" });

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(second);
            repository.Save(first);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.LoadAll();
            
            Assert.Equal(new[] { "Premier board", "Second board" }, loaded.Select(board => board.Title).ToArray());
        }
    }

    [Fact]
    public void A_blocker_removed_from_a_loaded_board_is_saved()
    {
        var board = new Board("Mon board", new[] { "Todo", "Done" });
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        
        board.AddCard(a);
        board.AddCard(b);

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            
            var loadedA = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            var loadedB = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == b.Id);
            
            loadedB.RemoveBlocker(loadedA);
            
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            
            var loadedB = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == b.Id);
            
            Assert.False(loadedB.IsBlocked);
        }
    }

    [Fact]
    public void A_card_priority_changed_on_a_loaded_board_is_saved()
    {
        var board = new Board("Mon board", new[] { "Todo", "Done" });
        var a = new Card("A");
        
        board.AddCard(a);
        
        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);

            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            card.ChangePriority(Priority.Urgent);
            
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);

            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            Assert.Equal(Priority.Urgent, card.Priority);
        }
    }

    [Fact]
    public void A_card_limit_date_changed_on_a_loaded_board_is_saved()
    {
        var board = new Board("Mon board", new[] { "Todo", "Done" });
        var a = new Card("A");
        
        var today = new DateOnly(2026, 12, 14);
        var limitDate = new DateOnly(2027, 8, 16);
        
        board.AddCard(a);
        
        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);

            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            card.ChangeLimitDate(limitDate, today);
            
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);

            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            Assert.Equal(limitDate, card.LimitDate);
        }
    }

    [Fact]
    public void Sub_tasks_of_a_card_are_saved_with_their_state_and_order()
    {
        var board = new Board("Mon board", new []{"Todo", "In Progress", "Done"});
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        a.AddSubTask("Vérifier les freins");
        a.AddSubTask("Regarder aux bougies");
        
        var subTask = a.SubTasks.First();
            
        a.CheckSubTask(subTask.Id);
        
        board.AddCard(a);
        
        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            Assert.Equal(new[] {"Changer l'huile", "Vérifier les freins", "Regarder aux bougies"}, card.SubTasks.Select(s => s.Title));
            Assert.Equal(new[] {true, false, false}, card.SubTasks.Select(s => s.IsCompleted));
        }
    }

    [Fact]
    public void A_sub_task_added_to_a_loaded_card_is_saved()
    {
        var board = new Board("Mon board", new []{"Todo", "In Progress", "Done"});
        var a = new Card("A");
        
        a.AddSubTask("Vérifier les freins");
        
        board.AddCard(a);
        
        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            context.Database.EnsureDeleted();
            context.Database.Migrate();
            
            repository.Save(board);
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            card.AddSubTask("Changer l'huile");
            
            repository.SaveChanges();
        }

        using (var context = CreateKanbanDbContext())
        {
            var repository = new BoardRepository(context);
            var loaded = repository.Load(board.Id);
            var card = loaded.Columns.SelectMany(c => c.Cards).Single(c => c.Id == a.Id);
            
            Assert.Equal(new[] {"Vérifier les freins", "Changer l'huile"}, card.SubTasks.Select(s => s.Title));
        }
    }
}
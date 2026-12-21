namespace Kanban.Domain.Tests;

public class BoardTests
{
    [Fact]
    public void Card_added_to_the_board_comes_in_first_column()
    {
        var board = new Board("Board", new [] { "Backlog", "Todo", "In Progress", "Done" });
        var card = new Card("A");

        board.AddCard(card);

        Assert.Contains(card, board.Columns[0].Cards);
    }

    [Fact]
    public void Cannot_add_a_card_to_empty_board()
    {
        var board = new Board("Board", Array.Empty<string>());
        
        Assert.Throws<InvalidOperationException>(() => board.AddCard(new Card("A")));
    }

    [Fact]
    public void Move_card_from_a_column_to_another_column()
    {
        var board = new Board("Board", new[] { "Backlog", "Todo" });
        var card = new Card("A");
        
        board.AddCard(card);

        var before = board.ColumnOf(card);
        
        board.MoveCard(card, "Todo");
        
        var after = board.ColumnOf(card);
        
        Assert.Equal("Backlog", before.Title);
        Assert.Equal("Todo", after.Title);
    }

    [Fact]
    public void Move_Card_to_an_inexistant_column()
    {
        var board = new Board("Board", new[] { "Backlog", "Todo" });
        var card = new Card("A");
        
        board.AddCard(card);
        
        var ex = Assert.Throws<InvalidOperationException>(() => board.MoveCard(card, "In Progress"));
        
        Assert.Contains("In Progress", ex.Message);
    }

    [Fact]
    public void Cannot_move_a_blocked_card_to_in_progress()
    {
        var board = new Board("Board", new[] { "Todo", "In Progress" });
        var a = new Card("A");
        var b = new Card("B");

        b.BlockedBy(a);
        
        board.AddCard(a);
        board.AddCard(b);
        
        Assert.Throws<InvalidOperationException>(() => board.MoveCard(b, "In Progress"));
    }

    [Fact]
    public void Can_move_a_card_to_in_progress_when_blockers_are_done()
    {
        var board = new Board("Board", new[] { "Todo", "In Progress" });
        var a = new Card("A");
        var b = new Card("B");

        b.BlockedBy(a);
        
        board.AddCard(a);
        board.AddCard(b);

        a.MarkAsDone();
        
        board.MoveCard(b, "In Progress");

        Assert.Equal("In Progress", board.ColumnOf(b).Title);
    }

    [Fact]
    public void Moving_a_card_to_the_last_column_marks_it_as_done()
    {
        var board = new Board("Board", new []{"Backlog", "Todo", "In Progress", "Done"});
        var a = new Card("A");
        
        board.AddCard(a);
        
        board.MoveCard(a, "Done");
        
        Assert.True(a.IsDone);
    }

    [Fact]
    public void Moving_a_card_out_of_the_last_column_marks_it_as_not_done()
    {
        var board = new Board("Board", new []{"In Progress", "Done"});
        var a = new Card("A");
        
        board.AddCard(a);
        
        board.MoveCard(a, "Done");
        board.MoveCard(a, "In Progress");
        
        Assert.False(a.IsDone);
    }

    [Fact]
    public void Removing_a_card_removes_it_from_the_board()
    {
        var board = new Board("Board", new []{"In Progress", "Done"});
        var a = new Card("A");
        
        board.AddCard(a);
        board.RemoveCard(a);
        
        Assert.DoesNotContain(a, board.Columns.SelectMany(c => c.Cards));
    }
    
    [Fact]
    public void Removing_a_card_unblocks_the_cards_it_was_blocking()
    {
        var board = new Board("Board", new[] { "In Progress", "Done" });
        var a = new Card("A");
        var b = new Card("B");

        b.BlockedBy(a);
        board.AddCard(a);
        board.AddCard(b);

        board.RemoveCard(a);

        Assert.False(b.IsBlocked);
    }
    
    [Fact]
    public void Cannot_move_a_blocked_card_to_the_last_column()
    {
        var board = new Board("Board", new[] { "Todo", "Done" });
        var a = new Card("A");
        var b = new Card("B");

        b.BlockedBy(a);
        board.AddCard(a);
        board.AddCard(b);

        Assert.Throws<InvalidOperationException>(() => board.MoveCard(b, "Done"));
        Assert.Equal("Todo", board.ColumnOf(b).Title);
    }

    [Fact]
    public void A_board_cannot_have_an_empty_title()
    {
        Assert.Throws<ArgumentException>(() => new Board("", new[] { "Todo", "In Progress", "Done" }));
    }

    [Fact]
    public void A_card_with_unchecked_sub_tasks_can_not_be_moved_to_the_last_column()
    {
        var board = new Board("Board", new []{"In Progress", "Done"});
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        board.AddCard(a);
        
        Assert.Throws<InvalidOperationException>(() => board.MoveCard(a, "Done"));
        Assert.False(a.IsDone);
        Assert.Equal("In Progress", board.ColumnOf(a).Title);
    }

    [Fact]
    public void A_card_with_all_sub_tasks_completed_can_be_moved_to_the_last_column()
    {
        var board = new Board("Board", new []{"In Progress", "Done"});
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subTask = a.SubTasks.First();
        
        a.CheckSubTask(subTask.Id);
        board.AddCard(a);
        board.MoveCard(a, "Done");
        
        Assert.Equal("Done", board.ColumnOf(a).Title);
        Assert.True(a.IsDone);
    }
    
    [Fact]
    public void A_card_with_unchecked_sub_tasks_can_be_moved_to_a_column_that_is_not_the_last()
    {
        var board = new Board("Board", new[] { "Todo", "In Progress", "Done" });
        var a = new Card("A");

        a.AddSubTask("Changer l'huile");
        board.AddCard(a);

        board.MoveCard(a, "In Progress");

        Assert.Equal("In Progress", board.ColumnOf(a).Title);
    }
}
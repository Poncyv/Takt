using Kanban.Contracts;

namespace Kanban.Domain.Tests;

public class CardTests
{
    [Fact]
    public void Card_is_blocked_when_it_has_a_blocker()
    {
        var a = new Card("A");
        var b = new Card("B");

        b.BlockedBy(a);
        
        Assert.True(b.IsBlocked);
    }

    [Fact]
    public void Card_is_not_blocked_when_its_blocker_is_done()
    {
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);

        a.MarkAsDone();
        
        Assert.False(b.IsBlocked);
    }

    [Fact]
    public void Blocking_creates_a_cycle_throws()
    {
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        
        Assert.Throws<InvalidOperationException>(() => a.BlockedBy(b));
    }

    [Fact]
    public void Card_cannot_block_itself()
    {
        var a = new Card("A");
        
        Assert.Throws<InvalidOperationException>(() => a.BlockedBy(a));
    }
    
    [Fact]
    public void Card_cannot_create_an_indirect_cycle()
    {
        var a = new Card("A");
        var b = new Card("B");
        var c = new Card("C");
        var d = new Card("D");
        
        b.BlockedBy(a);
        c.BlockedBy(b);
        d.BlockedBy(c);
        
        Assert.Throws<InvalidOperationException>(() => a.BlockedBy(d));
    }

    [Fact]
    public void Card_cannot_be_blocked_twice_by_the_same_card()
    {
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        
        Assert.Throws<InvalidOperationException>(() => b.BlockedBy(a));
    }

    [Fact]
    public void A_blocker_is_listed_in_the_blockers_of_the_card()
    {
        var a = new Card("A");
        var b = new Card("B");
        
        b.BlockedBy(a);
        
        Assert.Contains(a, b.Blockers);
    }

    [Fact]
    public void A_card_cannot_have_an_empty_title()
    {
        Assert.Throws<ArgumentException>(() => new Card(""));
    }

    [Fact]
    public void A_new_card_has_a_normal_priority()
    {
        var a = new Card("A");
        
        Assert.Equal(Priority.Normal, a.Priority);
    }
    
    [Fact]
    public void A_card_priority_cannot_be_outside_enum()
    {
        var a = new Card("A");

        Assert.Throws<ArgumentException>(() => a.ChangePriority((Priority)99));
        Assert.Equal(Priority.Normal, a.Priority);
    }

    [Theory]
    [InlineData(Priority.Low)]
    [InlineData(Priority.High)]
    [InlineData(Priority.Urgent)]
    public void A_card_priority_can_be_changed(Priority priority)
    {
        var a = new Card("A");
        
        a.ChangePriority(priority);
        Assert.Equal(priority, a.Priority);
    }
    
    [Fact]
    public void PriorityNames_matches_the_Priority_enum()
    {
        Assert.Equal(Enum.GetNames<Priority>(), PriorityNames.All);
    }

    [Fact]
    public void A_new_card_has_no_limit_date()
    {
        var a = new Card("A");
        
        Assert.Null(a.LimitDate);
    }
    
    [Fact]
    public void A_limit_date_set_to_today_is_accepted()
    {
        var a = new Card("A");
        var today = new DateOnly(2026, 12, 14);
        
        a.ChangeLimitDate(today, today);
        
        Assert.Equal(today, a.LimitDate);
    }
    
    [Fact]
    public void A_limit_date_cannot_be_fixed_in_the_past()
    {
        var a = new Card("A");
        var today = new DateOnly(2026, 12, 14);
        var limitDate = today.AddDays(-1);
        
        Assert.Throws<ArgumentException>(() => a.ChangeLimitDate(limitDate, today));
    }

    [Fact]
    public void A_null_date_removes_the_limit_date()
    {
        var a = new Card("A");
        var today = new DateOnly(2026, 12, 14);
        
        a.ChangeLimitDate(today, today);
        a.ChangeLimitDate(null, today);
        
        Assert.Null(a.LimitDate);
    }
    
    [Fact]
    public void A_limit_date_can_be_fixed_in_the_future()
    {
        var a = new Card("A");
        var today = new DateOnly(2026, 12, 14);
        var limitDate = today.AddDays(3);
        
        a.ChangeLimitDate(limitDate, today);
        
        Assert.Equal(limitDate, a.LimitDate);
    }

    [Fact]
    public void A_card_without_limit_date_is_not_overdue()
    {
        var a = new Card("A");
        var today = new DateOnly(2026, 12, 14);
        
        Assert.False(a.IsOverdue(today));
    }

    [Fact]
    public void A_card_with_a_date_before_today_is_overdue()
    {
        var a = new Card("A");
        var dayItWasSet = new DateOnly(2026, 12, 1);
        var limitDate = dayItWasSet.AddDays(3);
        
        a.ChangeLimitDate(limitDate, dayItWasSet);
        
        var today = new DateOnly(2026, 12, 12);
        
        Assert.True(a.IsOverdue(today));
    }

    [Fact]
    public void A_card_with_a_date_set_today_is_not_overdue()
    {
        var a = new Card("A");
        var today =  new DateOnly(2026, 12, 1);
        
        a.ChangeLimitDate(today, today);
        
        Assert.False(a.IsOverdue(today));
    }

    [Fact]
    public void A_finished_card_is_not_overdue()
    {
        var a = new Card("A");
        var dayItWasSet = new DateOnly(2026, 12, 1);
        var limitDate = dayItWasSet.AddDays(2);
        
        a.MarkAsDone();
        a.ChangeLimitDate(limitDate, dayItWasSet);
        
        var today = new DateOnly(2026, 12, 12);
        
        Assert.False(a.IsOverdue(today));
    }

    [Fact]
    public void A_new_card_has_no_sub_tasks()
    {
        var a = new Card("A");
        
        Assert.Empty(a.SubTasks);
    }

    [Fact]
    public void A_sub_task_can_be_added_to_a_card()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");

        var subTask = Assert.Single(a.SubTasks);
        
        Assert.Equal("Changer l'huile", subTask.Title);
        Assert.False(subTask.IsCompleted);
    }
    
    [Fact]
    public void An_unknown_sub_task_can_not_be_checked()
    {
        var a = new Card("A");
        
        Assert.Throws<ArgumentException>(() => a.CheckSubTask(Guid.NewGuid()));
    }

    [Fact]
    public void A_sub_task_can_be_checked()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subtask = Assert.Single(a.SubTasks);
        
        a.CheckSubTask(subtask.Id);
        
        Assert.True(subtask.IsCompleted);
    }

    [Fact]
    public void A_sub_task_checked_can_be_unchecked()
    {
        var  a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subtask = Assert.Single(a.SubTasks);
        
        a.CheckSubTask(subtask.Id);
        a.UncheckSubTask(subtask.Id);
        
        Assert.False(subtask.IsCompleted);
    }

    [Fact]
    public void A_sub_task_can_be_deleted()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        a.AddSubTask("Vérifier les freins");
        
        var subtask = a.SubTasks.First();
        
        a.RemoveSubTask(subtask.Id);
        
        var secondSubtask = Assert.Single(a.SubTasks);
        
        Assert.Equal("Vérifier les freins", secondSubtask.Title);
    }
    
    [Fact]
    public void A_sub_task_can_not_be_added_to_a_completed_card()
    {
        var a = new Card("A");
        
        a.AddSubTask("Vérifier les freins");
        a.MarkAsDone();
        
        Assert.Throws<InvalidOperationException>(() => a.AddSubTask("Changer l'huile"));
        Assert.Single(a.SubTasks);
    }
    
    [Fact]
    public void A_sub_task_can_not_be_checked_on_a_completed_card()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subTask = a.SubTasks.First();
        
        a.MarkAsDone();

        Assert.Throws<InvalidOperationException>(() => a.CheckSubTask(subTask.Id));
        Assert.False(subTask.IsCompleted);
    }
    
    [Fact]
    public void A_sub_task_can_not_be_unchecked_on_a_completed_card()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subTask = a.SubTasks.First();
        
        a.CheckSubTask(subTask.Id);
        a.MarkAsDone();

        Assert.Throws<InvalidOperationException>(() => a.UncheckSubTask(subTask.Id));
        Assert.True(subTask.IsCompleted);
    }
    
    [Fact]
    public void A_sub_task_can_not_be_removed_from_a_completed_card()
    {
        var a = new Card("A");
        
        a.AddSubTask("Changer l'huile");
        
        var subTask = a.SubTasks.First();
        
        a.MarkAsDone();
        
        Assert.Throws<InvalidOperationException>(() => a.RemoveSubTask(subTask.Id));
        Assert.Single(a.SubTasks);
    }
}
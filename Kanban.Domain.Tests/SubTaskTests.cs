namespace Kanban.Domain.Tests;

public class SubTaskTests
{
    [Theory]
    [InlineData("     ")]
    [InlineData("")]
    [InlineData(null)]
    public void A_sub_task_can_not_have_an_empty_title(string title)
    {
        Assert.Throws<ArgumentException>(() => new SubTask(title));
    }
}
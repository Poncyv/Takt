using Takt.Contracts;
using Takt.Domain;
using Takt.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TaktDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("TaktConnection")));
builder.Services.AddScoped<BoardRepository>();
builder.Services.AddCors(options =>
    options.AddPolicy("Web", policy => policy
        .WithOrigins("http://localhost:5136")
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TaktDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Web");

app.MapGet("/boards", (BoardRepository repository) =>
{
    var boards = repository.LoadAll();
    var dto = boards.Select(b => new BoardSummaryDto(b.Id, b.Title)).ToList();

    return Results.Ok(dto);
});
app.MapPost("/boards", (CreateBoardRequest request, BoardRepository repository) =>
{
    try
    {
        var board = new Board(request.Title, new[] { "Backlog", "Todo", "In Progress", "Done" });
        
        repository.Save(board);
        
        return Results.Created($"/boards/{board.Id}", new { board.Id });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
app.MapGet("/boards/{id:guid}", (Guid id, TimeProvider timeProvider, TimeZoneInfo timeZone, BoardRepository repository) =>
{
    var board = repository.Load(id);
    
    if (board is null)
        return Results.NotFound();

    var today = timeProvider.Today(timeZone);

    var dto = new BoardDto(
        board.Id,
        board.Title,
        board.Columns.Select(
            column => new ColumnDto(
                column.Title,
                column.Cards.Select(
                    card => new CardDto(
                        card.Id,
                        card.Title,
                        card.Priority.ToString(),
                        card.LimitDate,
                        card.IsOverdue(today),
                        card.IsDone,
                        card.IsBlocked,
                        card.Blockers.Select(
                            c => c.Id)
                            .ToList(),
                        card.SubTasks.Select(
                            sub => new SubTaskDto(
                                sub.Id,
                                sub.Title,
                                sub.IsCompleted))
                            .ToList()))
                    .ToList()))
            .ToList());
    
    return Results.Ok(dto);
});
app.MapPost("/boards/{boardId:guid}/cards", (Guid boardId, CreateCardRequest request, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
    
    if (board is null)
        return Results.NotFound();

    try
    {
        var card = new Card(request.Title);
    
        board.AddCard(card);
    
        repository.SaveChanges();
    
        return Results.Created($"/boards/{boardId}", new { card.Id });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
    
    if (board is null)
        return Results.NotFound();
    
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
    
    if (card is null)
        return Results.NotFound();

    try
    {
        board.MoveCard(card, request.Destination);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    
    repository.SaveChanges();

    return Results.NoContent();
});
app.MapDelete("/boards/{boardId:guid}/cards/{cardId:guid}", (Guid boardId, Guid cardId, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
    
    if (board is null)
        return Results.NotFound();
    
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
    
    if (card is null)
        return Results.NotFound();
    
    board.RemoveCard(card);
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/priority",
    (Guid boardId, Guid cardId, ChangeCardPriorityRequest request, BoardRepository repository) =>
    {
        var board = repository.Load(boardId);
        
        if (board is null)
            return Results.NotFound();
        
        var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
        if (card is null)
            return Results.NotFound();

        if (!PriorityNames.All.Contains(request.Priority))
            return Results.BadRequest($"Priorité invalide {request.Priority}");

        var priority = Enum.Parse<Priority>(request.Priority);
        
        card.ChangePriority(priority);
        
        repository.SaveChanges();
        
        return Results.NoContent();

    });
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/limit-date", (Guid boardId, Guid cardId, TimeProvider timeProvider, TimeZoneInfo timeZone, ChangeCardLimitDateRequest request, BoardRepository repository) => 
{
    var board = repository.Load(boardId);
        
    if (board is null)
        return Results.NotFound();
        
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
    if (card is null)
        return Results.NotFound();

    var today = timeProvider.Today(timeZone);

    try
    {
        card.ChangeLimitDate(request.LimitDate, today);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/blockers", (Guid boardId, Guid cardId, AddBlockerRequest request, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
    
    if (board is null)
        return Results.NotFound();
    
    var cards = board.Columns.SelectMany(column => column.Cards).ToList();
    var card = cards.SingleOrDefault(c => c.Id == cardId);
    var blocker = cards.SingleOrDefault(c => c.Id == request.BlockerId);
    
    if (card is null || blocker is null)
        return Results.NotFound();

    try
    {
        card.BlockedBy(blocker);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapDelete("/boards/{boardId:guid}/cards/{cardId:guid}/blockers/{blockerId:guid}",
    (Guid boardId, Guid cardId, Guid blockerId, BoardRepository repository) =>
    {
        var board = repository.Load(boardId);
        
        if (board is null)
            return Results.NotFound();
        
        var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);

        if (card is null)
            return Results.NotFound();
        
        var blocker = card.Blockers.SingleOrDefault(b => b.Id == blockerId);
        
        if (blocker is null)
            return Results.NotFound();
        
        card.RemoveBlocker(blocker);
        repository.SaveChanges();
        
        return Results.NoContent();
    });
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks", (Guid boardId, Guid cardId, AddSubTaskRequest request, BoardRepository repository) => 
{
    var board = repository.Load(boardId);
        
    if (board is null)
        return Results.NotFound();
        
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
    if (card is null)
        return Results.NotFound();

    try
    {
        card.AddSubTask(request.Title);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId:guid}/check", (Guid boardId, Guid cardId, Guid subTaskId, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
        
    if (board is null)
        return Results.NotFound();
        
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
    if (card is null)
        return Results.NotFound();

    try
    {
        card.CheckSubTask(subTaskId);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapPost("/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId:guid}/uncheck", (Guid boardId, Guid cardId, Guid subTaskId, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
        
    if (board is null)
        return Results.NotFound();
        
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
    if (card is null)
        return Results.NotFound();
    
    try
    {
        card.UncheckSubTask(subTaskId);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.MapDelete("/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId:guid}", (Guid boardId, Guid cardId, Guid subTaskId, BoardRepository repository) =>
{
    var board = repository.Load(boardId);
        
    if (board is null)
        return Results.NotFound();
        
    var card = board.Columns.SelectMany(column => column.Cards).SingleOrDefault(c => c.Id == cardId);
        
    if (card is null)
        return Results.NotFound();
    
    try
    {
        card.RemoveSubTask(subTaskId);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    
    repository.SaveChanges();
    
    return Results.NoContent();
});
app.Run();
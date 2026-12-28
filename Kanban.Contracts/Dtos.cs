using System.Text.Json.Serialization;

namespace Kanban.Contracts;

public record BoardDto(Guid Id, string Title, List<ColumnDto> Columns);

public record BoardSummaryDto(Guid Id, string Title);
public  record CreateBoardRequest(string Title);
public record ColumnDto(string Title, List<CardDto> Cards);
public record CardDto(Guid Id, string Title, string Priority, DateOnly? LimitDate, bool IsOverdue, bool IsDone, bool IsBlocked, List<Guid> BlockerIds, IReadOnlyList<SubTaskDto> SubTasks);
public record CreateCardRequest(string Title);
public record MoveCardRequest(string Destination);
public record ChangeCardPriorityRequest(string Priority);
public record ChangeCardLimitDateRequest([property: JsonRequired] DateOnly? LimitDate);
public record AddBlockerRequest(Guid BlockerId);
public record SubTaskDto(Guid Id, string Title, bool IsCompleted);
public record AddSubTaskRequest(string Title);
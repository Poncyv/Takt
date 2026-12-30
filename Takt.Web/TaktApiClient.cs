using System.Net;
using System.Net.Http.Json;
using Takt.Contracts;

namespace Takt.Web;

public class TaktApiClient (HttpClient http)
{
    private const string Unexpected = "Erreur inattendue";
    private const string CardNotFound = "Cette carte n'existe plus";
    private const string CardDone = "Une carte terminée ne peut plus changer ses sous-tâches";
    private const string SubTaskGone = "Cette sous-tâche n'existe plus";
    private const string CardOrBlockerNotFound = "Cette carte ou ce bloqueur n'existe plus";
    private const string BlockerConflict = "Impossible d'ajouter ce bloqueur : il est déjà présent ou il créerait une boucle";
    private const string MoveConflict = "Impossible de déplacer cette carte : elle est bloquée ou a des sous-tâches non terminées";
    private const string PriorityInvalid = "Priorité invalide";
    private const string DateLimitInvalid = "La date limite ne peut pas être dans le passé";

    public Task<string?> MoveCardAsync(Guid boardId, Guid cardId, string destination) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/move", new MoveCardRequest(destination)),
        notFound: CardNotFound,
        conflict: MoveConflict);
    
    public Task<string?> DeleteCardAsync(Guid boardId, Guid cardId) => SendAsync(
        () => http.DeleteAsync($"boards/{boardId}/cards/{cardId}"),
        notFound: CardNotFound
    );

    public Task<string?> ChangePriorityAsync(Guid boardId, Guid cardId, string priority) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/priority", new ChangeCardPriorityRequest(priority)),
        badRequest: PriorityInvalid,
        notFound: CardNotFound);

    public Task<string?> ChangeLimitDateAsync(Guid boardId, Guid cardId, DateOnly? limitDate) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/limit-date", new ChangeCardLimitDateRequest(limitDate)),
        badRequest: DateLimitInvalid,
        notFound: CardNotFound);
    
    public Task<string?> AddSubTaskAsync(Guid boardId, Guid cardId, string title) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/sub-tasks", new AddSubTaskRequest(title)),
        badRequest: "Le titre de la sous-tâche ne peut pas être vide",
        notFound: CardNotFound,
        conflict: CardDone);

    public Task<string?> DeleteSubTaskAsync(Guid boardId, Guid cardId, Guid subTaskId) => SendAsync(
        () => http.DeleteAsync($"boards/{boardId}/cards/{cardId}/sub-tasks/{subTaskId}"),
        badRequest: SubTaskGone,
        notFound: CardNotFound,
        conflict: CardDone);

    public Task<string?> ToggleSubTaskAsync(Guid boardId, Guid cardId, Guid subTaskId, bool isChecked)
    {
        var route = isChecked ? "check" : "uncheck";
        
        return SendAsync(
            () => http.PostAsync($"boards/{boardId}/cards/{cardId}/sub-tasks/{subTaskId}/{route}", null),
            badRequest: SubTaskGone,
            notFound: CardNotFound,
            conflict: CardDone);
    }
    
    public Task<string?> AddBlockerAsync(Guid boardId, Guid cardId, Guid blockerId) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/blockers", new AddBlockerRequest(blockerId)),
        notFound: CardOrBlockerNotFound,
        conflict: BlockerConflict
    );

    public Task<string?> RemoveBlockerAsync(Guid boardId, Guid cardId, Guid blockerId) => SendAsync(
        () => http.DeleteAsync($"boards/{boardId}/cards/{cardId}/blockers/{blockerId}"),
        notFound: CardOrBlockerNotFound
    );

    private static async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> request, string? badRequest = null, string? notFound = null, string? conflict = null)
    {
        try
        {
            var response = await request();

            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest => badRequest ?? Unexpected,
                HttpStatusCode.Conflict => conflict ?? Unexpected,
                HttpStatusCode.NoContent => null,
                HttpStatusCode.NotFound => notFound ?? Unexpected,
                _ => Unexpected
            };
        }
        catch (HttpRequestException)
        {
            return "Impossible de joindre le serveur";
        }
    }
}
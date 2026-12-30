using System.Net;
using System.Net.Http.Json;
using Takt.Contracts;

namespace Takt.Web;

public class TaktApiClient (HttpClient http)
{
    private const string Unexpected = "Erreur inattendue";
    private const string CardGone = "Cette carte n'existe plus";
    private const string CardDone = "Une carte terminée ne peut plus changer ses sous-tâches";
    private const string SubTaskGone = "Cette sous-tâche n'existe plus";

    public Task<string?> AddSubTaskAsync(Guid boardId, Guid cardId, string title) => SendAsync(
        () => http.PostAsJsonAsync($"boards/{boardId}/cards/{cardId}/sub-tasks", new AddSubTaskRequest(title)),
        badRequest: "Le titre de la sous-tâche ne peut pas être vide",
        notFound: CardGone,
        conflict: CardDone);

    public Task<string?> DeleteSubTaskAsync(Guid boardId, Guid cardId, Guid subTaskId) => SendAsync(
        () => http.DeleteAsync($"boards/{boardId}/cards/{cardId}/sub-tasks/{subTaskId}"),
        badRequest: SubTaskGone,
        notFound: CardGone,
        conflict: CardDone);

    public Task<string?> ToggleSubTaskAsync(Guid boardId, Guid cardId, Guid subTaskId, bool isChecked)
    {
        var route = isChecked ? "check" : "uncheck";
        
        return SendAsync(
            () => http.PostAsync($"boards/{boardId}/cards/{cardId}/sub-tasks/{subTaskId}/{route}", null),
            badRequest: SubTaskGone,
            notFound: CardGone,
            conflict: CardDone);
    }

    private static async Task<string?> SendAsync(Func<Task<HttpResponseMessage>> request, string? badRequest = null, string? notFound = null, string? conflict = null)
    {
        try
        {
            var response = await request();

            return response.StatusCode switch
            {
                HttpStatusCode.NoContent => null,
                HttpStatusCode.BadRequest => badRequest ?? Unexpected,
                HttpStatusCode.NotFound => notFound ?? Unexpected,
                HttpStatusCode.Conflict => conflict ?? Unexpected,
                _ => Unexpected
            };
        }
        catch (HttpRequestException)
        {
            return "Impossible de joindre le serveur";
        }
    }
}
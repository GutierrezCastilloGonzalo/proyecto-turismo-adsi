using System.Text.Json;
using Assistant.Application.Assistant;
using Assistant.Application.Assistant.Queries;
using Assistant.Domain.Authorization.Resources;
using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Assistant.Api.Controllers;

public sealed record ChatHistoryItem(string Role, string Content);

public sealed record ChatRequest(
    string Message,
    IReadOnlyList<ChatHistoryItem> History,
    string? ConversationId = null
);

[ApiController]
[Route("api/assistant")]
[Tags("Assistant")]
[Authorize]
public sealed class AssistantController(ISender sender) : ControllerBase
{
    private const int TextChunkSize = 100;

    [HttpPost("chat")]
    [AuthorizePermission("Assistant", AssistantResource.Actions.UseChat)]
    [EnableRateLimiting("assistant-chat")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task Chat([FromBody] ChatRequest request, CancellationToken ct)
    {
        AssistantAnswer answer;
        try
        {
            answer = await sender.Send(
                new SendChatMessageQuery(
                    request.History.Select(h => new LlmMessage(h.Role, h.Content)).ToList(),
                    request.Message,
                    request.ConversationId
                ),
                ct
            );
        }
        catch (HttpRequestException)
        {
            Response.StatusCode = StatusCodes.Status502BadGateway;
            await Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status502BadGateway,
                    Title = "Asistente no disponible",
                    Detail =
                        "El asistente no está disponible en este momento. "
                        + "Intenta de nuevo en unos minutos.",
                },
                cancellationToken: ct
            );
            return;
        }

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";

        foreach (var tool in answer.ToolsUsed)
        {
            await WriteEventAsync(JsonSerializer.Serialize(new { tool }), ct);
        }

        foreach (var chunk in ChunkText(answer.Text))
        {
            await WriteEventAsync(JsonSerializer.Serialize(new { text = chunk }), ct);
        }

        await Response.WriteAsync("data: [DONE]\n\n", ct);
        await Response.Body.FlushAsync(ct);
    }

    private async Task WriteEventAsync(string json, CancellationToken ct)
    {
        await Response.WriteAsync($"data: {json}\n\n", ct);
        await Response.Body.FlushAsync(ct);
    }

    private static IEnumerable<string> ChunkText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = new System.Text.StringBuilder();
        foreach (var word in words)
        {
            if (current.Length + word.Length + 1 > TextChunkSize && current.Length > 0)
            {
                yield return current.ToString();
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append(' ');
            }

            current.Append(word);
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }
}

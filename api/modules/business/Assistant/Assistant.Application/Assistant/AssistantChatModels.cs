namespace Assistant.Application.Assistant;

/// <summary>Turno de conversación en el formato de la Responses API.</summary>
public sealed record LlmMessage(string Role, string Content);

public sealed record LlmToolCall(string Id, string Name, string ArgumentsJson);

public sealed record LlmTurnResult(string? Text, IReadOnlyList<LlmToolCall> ToolCalls);

public interface IAssistantChatClient
{
    /// <summary>Turno final sin tools: stremea solo el texto de la respuesta.</summary>
    IAsyncEnumerable<string> StreamCompletionAsync(
        IReadOnlyList<LlmMessage> messages,
        CancellationToken ct = default,
        string? sessionId = null
    );

    /// <summary>Turno con tools (sin stream): devuelve texto y function calls.</summary>
    Task<LlmTurnResult> GetToolTurnAsync(
        IReadOnlyList<LlmMessage> messages,
        string toolsJson,
        CancellationToken ct = default,
        string? sessionId = null
    );
}

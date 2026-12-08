using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Assistant.Application.Assistant;
using Microsoft.Extensions.Options;

namespace Assistant.Infrastructure.Llm;

/// <summary>
/// Cliente HTTP contra la Responses API compatible OpenAI (OpenCode Go).
/// Los eventos SSE de texto son `response.output_text.delta`; el turno
/// con tools se pide sin stream y se parsea el arreglo `output`.
/// </summary>
public sealed class OpenAiCompatibleChatClient : IAssistantChatClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
    };

    private readonly HttpClient _http;
    private readonly AssistantSettings _settings;

    public OpenAiCompatibleChatClient(HttpClient http, IOptions<AssistantSettings> options)
    {
        _http = http;
        _settings = options.Value;

        if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _settings.ApiKey
            );
        }

        if (!_http.DefaultRequestHeaders.Contains("User-Agent"))
        {
            _http.DefaultRequestHeaders.Add("User-Agent", "tourism-hub-assistant/1.0");
        }
    }

    public async IAsyncEnumerable<string> StreamCompletionAsync(
        IReadOnlyList<LlmMessage> messages,
        [EnumeratorCancellation] CancellationToken ct = default,
        string? sessionId = null
    )
    {
        using var request = BuildRequest(messages, stream: true, toolsJson: null, sessionId);
        using var response = await _http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            ct
        );
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            var payload = line["data:".Length..].Trim();
            if (payload is "[DONE]" or "")
            {
                continue;
            }

            string? delta = null;
            string? eventType = null;
            try
            {
                using var doc = JsonDocument.Parse(payload);
                if (doc.RootElement.TryGetProperty("type", out var type))
                {
                    eventType = type.GetString();
                }

                if (
                    eventType == "response.output_text.delta"
                    && doc.RootElement.TryGetProperty("delta", out var deltaProp)
                )
                {
                    delta = deltaProp.GetString();
                }
            }
            catch (JsonException)
            {
                continue;
            }

            if (eventType == "response.completed")
            {
                yield break;
            }

            if (!string.IsNullOrEmpty(delta))
            {
                yield return delta;
            }
        }
    }

    public async Task<LlmTurnResult> GetToolTurnAsync(
        IReadOnlyList<LlmMessage> messages,
        string toolsJson,
        CancellationToken ct = default,
        string? sessionId = null
    )
    {
        using var request = BuildRequest(messages, stream: false, toolsJson: toolsJson, sessionId);
        using var response = await _http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(ct),
            cancellationToken: ct
        );

        var textParts = new List<string>();
        var toolCalls = new List<LlmToolCall>();

        if (
            doc.RootElement.TryGetProperty("output_text", out var outputText)
            && outputText.ValueKind == JsonValueKind.String
        )
        {
            var direct = outputText.GetString();
            if (!string.IsNullOrEmpty(direct))
            {
                textParts.Add(direct);
            }
        }

        if (
            doc.RootElement.TryGetProperty("output", out var output)
            && output.ValueKind == JsonValueKind.Array
        )
        {
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("type", out var typeProp))
                {
                    continue;
                }

                var itemType = typeProp.GetString();
                if (itemType == "function_call")
                {
                    var id =
                        item.TryGetProperty("call_id", out var callId)
                        && callId.ValueKind == JsonValueKind.String
                            ? callId.GetString() ?? ""
                        : item.TryGetProperty("id", out var fid)
                        && fid.ValueKind == JsonValueKind.String
                            ? fid.GetString() ?? ""
                        : "";
                    var name =
                        item.TryGetProperty("name", out var nameProp)
                        && nameProp.ValueKind == JsonValueKind.String
                            ? nameProp.GetString() ?? ""
                            : "";
                    var args =
                        item.TryGetProperty("arguments", out var argsProp)
                        && argsProp.ValueKind == JsonValueKind.String
                            ? argsProp.GetString() ?? "{}"
                            : "{}";
                    toolCalls.Add(new LlmToolCall(id, name, args));
                }
                else if (
                    itemType == "message"
                    && item.TryGetProperty("content", out var content)
                    && content.ValueKind == JsonValueKind.Array
                )
                {
                    foreach (var part in content.EnumerateArray())
                    {
                        if (
                            part.TryGetProperty("type", out var partType)
                            && partType.GetString() is "output_text" or "text"
                            && part.TryGetProperty("text", out var textProp)
                            && textProp.ValueKind == JsonValueKind.String
                        )
                        {
                            var text = textProp.GetString();
                            if (!string.IsNullOrEmpty(text))
                            {
                                textParts.Add(text);
                            }
                        }
                    }
                }
            }
        }

        return new LlmTurnResult(textParts.Count > 0 ? string.Concat(textParts) : null, toolCalls);
    }

    private HttpRequestMessage BuildRequest(
        IReadOnlyList<LlmMessage> messages,
        bool stream,
        string? toolsJson,
        string? sessionId
    )
    {
        var input = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray();

        var body = new Dictionary<string, object?>
        {
            ["model"] = _settings.Model,
            ["input"] = input,
            ["stream"] = stream,
        };

        if (_settings.MaxTokens > 0)
        {
            body["max_output_tokens"] = _settings.MaxTokens;
        }

        var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(new Uri(_settings.BaseUrl.TrimEnd('/') + "/"), "responses")
        )
        {
            Content = JsonContent.Create(
                toolsJson is null
                    ? body
                    : new Dictionary<string, object?>(body)
                    {
                        ["tools"] = JsonDocument.Parse(toolsJson).RootElement.Clone(),
                    },
                options: JsonOptions
            ),
        };
        request.Headers.Add("x-opencode-session", sessionId ?? Guid.NewGuid().ToString("N"));
        return request;
    }
}

using System.Net;
using System.Text;
using Assistant.Application.Assistant;
using Assistant.Infrastructure.Llm;
using Microsoft.Extensions.Options;

namespace Assistant.UnitTests;

public sealed class LlmClientTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        private readonly string _payload;

        public FakeHandler(string payload) => _payload = payload;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            LastRequest = request;
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_payload, Encoding.UTF8, "text/event-stream"),
                }
            );
        }
    }

    private sealed class JsonHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }
        private readonly string _json;

        public JsonHandler(string json) => _json = json;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            LastRequest = request;
            if (request.Content is not null)
            {
                LastBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json"),
            };
        }
    }

    private static OpenAiCompatibleChatClient CreateClient(
        HttpMessageHandler handler,
        string apiKey = "test-key"
    )
    {
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://opencode.ai/inference/go/openai/v1/"),
        };
        var options = Options.Create(
            new AssistantSettings { ApiKey = apiKey, Model = "muse-spark-1.3-contributor" }
        );
        return new OpenAiCompatibleChatClient(http, options);
    }

    [Fact]
    public async Task StreamCompletionAsync_JoinsResponseDeltas()
    {
        var sse =
            "data: {\"type\":\"response.output_text.delta\",\"delta\":\"Ho\"}\n\n"
            + "data: {\"type\":\"response.output_text.delta\",\"delta\":\"la\"}\n\n"
            + "data: {\"type\":\"response.completed\",\"response\":{}}\n\n";
        var client = CreateClient(new FakeHandler(sse));

        var sb = new StringBuilder();
        await foreach (
            var chunk in client.StreamCompletionAsync(
                [new LlmMessage("user", "Hola")],
                CancellationToken.None
            )
        )
        {
            sb.Append(chunk);
        }

        Assert.Equal("Hola", sb.ToString());
    }

    [Fact]
    public async Task GetToolTurnAsync_ParsesTextAndFunctionCall()
    {
        var json =
            "{\"output\":["
            + "{\"type\":\"message\",\"content\":[{\"type\":\"output_text\",\"text\":\"Voy a consultar.\"}]},"
            + "{\"type\":\"function_call\",\"call_id\":\"c1\",\"name\":\"get_sales_kpis\",\"arguments\":\"{\\\"from\\\":\\\"2026-11-01\\\"}\"}"
            + "]}";
        var client = CreateClient(new JsonHandler(json));

        var turn = await client.GetToolTurnAsync([new LlmMessage("user", "Ventas del mes")], "[]");

        Assert.Equal("Voy a consultar.", turn.Text);
        var tool = Assert.Single(turn.ToolCalls);
        Assert.Equal("c1", tool.Id);
        Assert.Equal("get_sales_kpis", tool.Name);
        Assert.Contains("2026-11-01", tool.ArgumentsJson);
    }

    [Fact]
    public async Task GetToolTurnAsync_SendsConfiguredMaxOutputTokens()
    {
        var handler = new JsonHandler("{\"output\":[]}");
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://opencode.ai/inference/go/openai/v1/"),
        };
        var settings = new AssistantSettings { ApiKey = "k", MaxTokens = 7777 };
        var client = new OpenAiCompatibleChatClient(http, Options.Create(settings));

        await client.GetToolTurnAsync([new LlmMessage("user", "Hola")], "[]");

        Assert.Contains(
            "\"max_output_tokens\":7777",
            (handler.LastBody ?? "").Replace(" ", string.Empty)
        );
    }

    [Fact]
    public void Constructor_WithoutApiKey_OmitsAuthorizationHeader()
    {
        var handler = new FakeHandler("data: [DONE]\n\n");
        _ = CreateClient(handler, apiKey: "");

        Assert.Null(handler.LastRequest?.Headers.Authorization);
    }

    [Fact]
    public async Task Client_SendsSessionHeader()
    {
        var handler = new FakeHandler("data: [DONE]\n\n");
        var client = CreateClient(handler);

        await foreach (
            var _ in client.StreamCompletionAsync(
                [new LlmMessage("user", "Hola")],
                CancellationToken.None,
                "sesion-abc"
            )
        ) { }

        Assert.Equal(
            "sesion-abc",
            handler.LastRequest?.Headers.GetValues("x-opencode-session").Single()
        );
    }

    [Fact]
    public async Task Constructor_WithApiKey_SendsBearerHeader()
    {
        var handler = new FakeHandler("data: [DONE]\n\n");
        var client = CreateClient(handler, apiKey: "secret-key");

        await foreach (
            var _ in client.StreamCompletionAsync(
                [new LlmMessage("user", "Hola")],
                CancellationToken.None
            )
        ) { }

        Assert.Equal("Bearer", handler.LastRequest?.Headers.Authorization?.Scheme);
    }
}

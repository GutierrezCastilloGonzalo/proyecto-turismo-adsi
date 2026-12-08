using Assistant.Application.Assistant;
using Assistant.Application.Assistant.Queries;
using Auth.Domain.Repositories;
using Billing.Application.Dtos;
using Billing.Application.PaymentHolders.Queries;
using Billing.Application.Payments.Queries;
using Catalog.Application.Itineraries.Dtos;
using Catalog.Application.Itineraries.Queries;
using Catalog.Application.Tours.Dtos;
using Catalog.Application.Tours.Queries;
using FluentValidation;
using MediatR;
using Operations.Application.Incidents.Dtos;
using Operations.Application.Incidents.Queries;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Application.ExchangeRates.Queries;
using Sales.Application.Bookings.Queries;
using Sales.Application.Customers.Dtos;
using Sales.Application.Customers.Queries;
using Sales.Application.Dashboard.Dtos;
using Sales.Application.Dashboard.Queries;
using Sales.Application.Sellers.Dtos;
using Sales.Application.Sellers.Queries;
using Setup.Domain.Context;
using Setup.Domain.Pagination;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Application.Suppliers.Queries;

namespace Assistant.UnitTests;

public sealed class SendChatMessageTests
{
    private sealed class FakeChatClient : IAssistantChatClient
    {
        private readonly Queue<LlmTurnResult> _turns;
        private readonly string _streamedText;
        public List<string> SeenToolsJson { get; } = [];
        public List<IReadOnlyList<LlmMessage>> SeenMessageBatches { get; } = [];
        public int StreamCalls { get; private set; }

        public FakeChatClient(string streamedText, params LlmTurnResult[] turns)
        {
            _streamedText = streamedText;
            _turns = new Queue<LlmTurnResult>(turns);
        }

        public FakeChatClient(params LlmTurnResult[] turns)
            : this("", turns) { }

        public async IAsyncEnumerable<string> StreamCompletionAsync(
            IReadOnlyList<LlmMessage> messages,
            CancellationToken ct = default,
            string? sessionId = null
        )
        {
            StreamCalls++;
            await Task.Yield();
            if (!string.IsNullOrEmpty(_streamedText))
            {
                yield return _streamedText;
            }
        }

        public Task<LlmTurnResult> GetToolTurnAsync(
            IReadOnlyList<LlmMessage> messages,
            string toolsJson,
            CancellationToken ct = default,
            string? sessionId = null
        )
        {
            SeenToolsJson.Add(toolsJson);
            SeenMessageBatches.Add(messages);
            return Task.FromResult(_turns.Dequeue());
        }
    }

    private sealed class FakeSender : ISender
    {
        public List<object> Sent { get; } = [];
        private readonly Func<object, CancellationToken, Task<object?>> _respond;

        public FakeSender(Func<object, CancellationToken, Task<object?>> respond) =>
            _respond = respond;

        public async Task<TResponse> Send<TResponse>(
            IRequest<TResponse> request,
            CancellationToken cancellationToken = default
        )
        {
            Sent.Add(request);
            return (TResponse)(await _respond(request, cancellationToken))!;
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
        {
            Sent.Add(request);
            return _respond(request, cancellationToken);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest => throw new NotImplementedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public IAsyncEnumerable<object?> CreateStream(
            object request,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task Publish(object notification, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task Publish<TNotification>(
            TNotification notification,
            CancellationToken cancellationToken = default
        )
            where TNotification : INotification => throw new NotImplementedException();
    }

    private sealed class FakeUserContext(Guid? accountId) : ICurrentUserContext
    {
        public bool IsAuthenticated => accountId.HasValue;
        public Guid? AccountId => accountId;
        public string? FullName => null;
        public string? AvatarUrl => null;
        public string? Email => null;
        public string? Alias => null;
        public IReadOnlyCollection<string> Roles => [];
    }

    private sealed class FakePermissionRepo(IReadOnlySet<string> keys) : IUserPermissionRepository
    {
        public Task<IReadOnlySet<string>> GetPermissionKeysAsync(
            Guid accountId,
            CancellationToken ct = default
        ) => Task.FromResult(keys);

        public Task<IReadOnlyList<string>> GetRoleNamesAsync(
            Guid accountId,
            CancellationToken ct = default
        ) => Task.FromResult<IReadOnlyList<string>>([]);
    }

    private static readonly Guid TestAccountId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static SendChatMessageQueryHandler CreateHandler(
        FakeChatClient client,
        FakeSender sender,
        IReadOnlySet<string>? permissionKeys = null
    )
    {
        var validator = new SendChatMessageQueryValidator();
        var settings = Microsoft.Extensions.Options.Options.Create(new AssistantSettings());
        return new SendChatMessageQueryHandler(
            sender,
            client,
            settings,
            new FakeUserContext(TestAccountId),
            new FakePermissionRepo(permissionKeys ?? new HashSet<string> { "*:*" }),
            validator
        );
    }

    [Fact]
    public async Task Validator_RejectsEmptyMessage()
    {
        var validator = new SendChatMessageQueryValidator();
        var result = await validator.ValidateAsync(new SendChatMessageQuery([], ""));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Validator_RejectsMessageOver2000Chars()
    {
        var validator = new SendChatMessageQueryValidator();
        var result = await validator.ValidateAsync(
            new SendChatMessageQuery([], new string('a', 2001))
        );

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Handler_EnviaSystemPromptPrimeroYMensajeDelUsuario()
    {
        var sender = new FakeSender(
            (request, _) => throw new InvalidOperationException("No debe llamar tools")
        );
        var client = new FakeChatClient(new LlmTurnResult("Hola, ¿en qué te ayudo?", []));
        var handler = CreateHandler(client, sender);

        await handler.Handle(new SendChatMessageQuery([], "Hola"), CancellationToken.None);

        var firstBatch = Assert.Single(client.SeenMessageBatches);
        Assert.Equal("system", firstBatch[0].Role);
        Assert.NotEmpty(firstBatch[0].Content);
        var last = firstBatch[^1];
        Assert.Equal("user", last.Role);
        Assert.Equal("Hola", last.Content);
    }

    [Fact]
    public async Task Handler_DispatchesToolAndFeedsResultBack()
    {
        var kpis = new SalesKpisResponse(1000m, [], 2, 3, 66.6m, 500m, 4, 250m, null);
        var sender = new FakeSender(
            (request, _) =>
                Task.FromResult<object?>(
                    request is GetSalesKpisQuery ? kpis : throw new InvalidOperationException()
                )
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [
                    new LlmToolCall(
                        "c1",
                        "get_sales_kpis",
                        "{\"from\":\"2026-11-01\",\"to\":\"2026-11-10\"}"
                    ),
                ]
            ),
            new LlmTurnResult("Las ventas suman 1000.", [])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "¿Cuánto vendimos del 1 al 10?"),
            CancellationToken.None
        );

        var kpisQuery = Assert.IsType<GetSalesKpisQuery>(Assert.Single(sender.Sent));
        Assert.Equal(new DateOnly(2026, 11, 1), kpisQuery.From);
        Assert.Equal("Las ventas suman 1000.", answer.Text);
        Assert.Equal(["get_sales_kpis"], answer.ToolsUsed);
    }

    [Fact]
    public async Task Handler_DeniedToolNeverReachesSender()
    {
        var sender = new FakeSender(
            (request, _) => throw new InvalidOperationException("ISender no debe llamarse")
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [
                    new LlmToolCall(
                        "c1",
                        "get_sales_kpis",
                        "{\"from\":\"2026-11-01\",\"to\":\"2026-11-10\"}"
                    ),
                ]
            ),
            new LlmTurnResult("No tienes acceso a ventas.", [])
        );
        var handler = CreateHandler(client, sender, new HashSet<string> { "Assistant:UseChat" });

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Dame los KPIs"),
            CancellationToken.None
        );

        Assert.Empty(sender.Sent);
        Assert.Empty(answer.ToolsUsed);
        Assert.Equal("No tienes acceso a ventas.", answer.Text);
        var deniedNote = string.Concat(
            client.SeenMessageBatches.SelectMany(b => b).Select(m => m.Content)
        );
        Assert.Contains("Booking:ViewResource", deniedNote);
    }

    [Fact]
    public async Task Handler_ExactPermissionAllowsDispatch()
    {
        var kpis = new SalesKpisResponse(1000m, [], 2, 3, 66.6m, 500m, 4, 250m, null);
        var sender = new FakeSender(
            (request, _) =>
                Task.FromResult<object?>(
                    request is GetSalesKpisQuery ? kpis : throw new InvalidOperationException()
                )
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [
                    new LlmToolCall(
                        "c1",
                        "get_sales_kpis",
                        "{\"from\":\"2026-11-01\",\"to\":\"2026-11-10\"}"
                    ),
                ]
            ),
            new LlmTurnResult("Ventas: 1000.", [])
        );
        var handler = CreateHandler(client, sender, new HashSet<string> { "Booking:ViewResource" });

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "¿Cuánto vendimos?"),
            CancellationToken.None
        );

        Assert.Single(sender.Sent);
        Assert.Equal(["get_sales_kpis"], answer.ToolsUsed);
    }

    [Fact]
    public async Task Handler_DispatchesCustomerTools()
    {
        var customerId = Guid.NewGuid();
        var sender = new FakeSender(
            (request, _) =>
                Task.FromResult<object?>(
                    request switch
                    {
                        GetCustomersQuery q => new PagedResponse<CustomerResponse>(
                            [],
                            0,
                            q.Page,
                            q.PageSize
                        ),
                        GetCustomerByIdQuery => new CustomerResponse(
                            customerId,
                            Guid.NewGuid(),
                            "Person",
                            "Ana",
                            null,
                            null,
                            Guid.NewGuid(),
                            "es",
                            "Español",
                            null,
                            null,
                            [],
                            [],
                            [],
                            true,
                            DateTimeOffset.UtcNow,
                            null,
                            null
                        ),
                        _ => throw new InvalidOperationException(),
                    }
                )
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [new LlmToolCall("c1", "search_customers", "{\"text\":\"Ana\"}")]
            ),
            new LlmTurnResult(
                null,
                [new LlmToolCall("c2", "get_customer_by_id", $"{{\"id\":\"{customerId}\"}}")]
            ),
            new LlmTurnResult("Listo.", [])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Busca a Ana y trae su ficha"),
            CancellationToken.None
        );

        Assert.Equal(2, sender.Sent.Count);
        Assert.IsType<GetCustomersQuery>(sender.Sent[0]);
        var byId = Assert.IsType<GetCustomerByIdQuery>(sender.Sent[1]);
        Assert.Equal(customerId, byId.Id);
        Assert.Equal(["search_customers", "get_customer_by_id"], answer.ToolsUsed);
    }

    [Fact]
    public async Task Handler_DispatchesTourTools()
    {
        var tourId = Guid.NewGuid();
        var sender = new FakeSender(
            (request, _) =>
                Task.FromResult<object?>(
                    request switch
                    {
                        GetToursQuery => new PagedResponse<TourResponse>([], 0, 1, 5),
                        GetTourByIdQuery => new TourResponse(
                            tourId,
                            "Machu Picchu",
                            null,
                            2,
                            1,
                            true,
                            DateTimeOffset.UtcNow,
                            null,
                            null
                        ),
                        GetItinerariesByTourQuery => new List<ItineraryResponse>(),
                        _ => throw new InvalidOperationException(),
                    }
                )
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [new LlmToolCall("c1", "search_tours", "{\"text\":\"Machu\"}")]
            ),
            new LlmTurnResult(
                null,
                [new LlmToolCall("c2", "get_tour_by_id", $"{{\"id\":\"{tourId}\"}}")]
            ),
            new LlmTurnResult(
                null,
                [new LlmToolCall("c3", "get_tour_itinerary", $"{{\"tourId\":\"{tourId}\"}}")]
            ),
            new LlmTurnResult("Listo.", [])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Tours de Machu con itinerario"),
            CancellationToken.None
        );

        Assert.Equal(3, sender.Sent.Count);
        Assert.IsType<GetToursQuery>(sender.Sent[0]);
        Assert.IsType<GetTourByIdQuery>(sender.Sent[1]);
        var itin = Assert.IsType<GetItinerariesByTourQuery>(sender.Sent[2]);
        Assert.Equal(tourId, itin.TourId);
        Assert.Equal(["search_tours", "get_tour_by_id", "get_tour_itinerary"], answer.ToolsUsed);
    }

    [Fact]
    public async Task Handler_DispatchesBatch2Tools()
    {
        var sender = new FakeSender(
            (request, _) =>
                Task.FromResult<object?>(
                    request switch
                    {
                        GetSellersQuery q => new PagedResponse<SellerResponse>(
                            [],
                            0,
                            q.Page,
                            q.PageSize
                        ),
                        SearchPaymentsQuery => new PagedResponse<PaymentInboxItemResponse>(
                            [],
                            0,
                            1,
                            5
                        ),
                        SearchReceivablesQuery => new PagedResponse<ReceivableResponse>(
                            [],
                            0,
                            1,
                            5
                        ),
                        GetIncidentsQuery => new PagedResponse<IncidentResponse>([], 0, 1, 5),
                        GetLatestExchangeRateQuery => new ExchangeRateResponse(
                            Guid.NewGuid(),
                            DateOnly.FromDateTime(DateTime.UtcNow),
                            Guid.NewGuid(),
                            "USD",
                            null,
                            null,
                            Guid.NewGuid(),
                            "PEN",
                            null,
                            null,
                            3.7m,
                            3.72m,
                            true,
                            DateTimeOffset.UtcNow,
                            null,
                            null
                        ),
                        GetSuppliersQuery q => new PagedResponse<SupplierResponse>(
                            [],
                            0,
                            q.Page,
                            q.PageSize
                        ),
                        _ => throw new InvalidOperationException(),
                    }
                )
        );
        var client = new FakeChatClient(
            new LlmTurnResult(
                null,
                [
                    new LlmToolCall("c1", "search_sellers", "{\"text\":\"Luis\"}"),
                    new LlmToolCall("c2", "search_payments", "{\"status\":\"Verifying\"}"),
                    new LlmToolCall("c3", "search_receivables", "{}"),
                ]
            ),
            new LlmTurnResult(
                null,
                [
                    new LlmToolCall("c4", "search_incidents", "{\"status\":\"Abierto\"}"),
                    new LlmToolCall(
                        "c5",
                        "get_exchange_rate",
                        "{\"baseCurrency\":\"USD\",\"targetCurrency\":\"PEN\"}"
                    ),
                    new LlmToolCall("c6", "search_suppliers", "{}"),
                ]
            ),
            new LlmTurnResult("Listo.", [])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Dame el panorama operativo"),
            CancellationToken.None
        );

        Assert.Equal(6, sender.Sent.Count);
        Assert.IsType<GetSellersQuery>(sender.Sent[0]);
        var payments = Assert.IsType<SearchPaymentsQuery>(sender.Sent[1]);
        Assert.Equal("Verifying", payments.Status);
        Assert.IsType<SearchReceivablesQuery>(sender.Sent[2]);
        var incidents = Assert.IsType<GetIncidentsQuery>(sender.Sent[3]);
        Assert.Equal("Abierto", incidents.Status);
        var fx = Assert.IsType<GetLatestExchangeRateQuery>(sender.Sent[4]);
        Assert.Equal("USD", fx.BaseCurrency);
        Assert.Equal("PEN", fx.TargetCurrency);
        Assert.IsType<GetSuppliersQuery>(sender.Sent[5]);
        Assert.Equal(
            [
                "search_sellers",
                "search_payments",
                "search_receivables",
                "search_incidents",
                "get_exchange_rate",
                "search_suppliers",
            ],
            answer.ToolsUsed
        );
    }

    [Fact]
    public void BuildAppLink_ResuelveFichaListadoYDashboard()
    {
        var booking = AssistantTools.Find("get_booking_by_id")!;
        Assert.Equal(
            "/bookings/515727e4-e3f5-426b-9a12-bf998db83880",
            AssistantTools.BuildAppLink(
                booking,
                "{\"id\":\"515727e4-e3f5-426b-9a12-bf998db83880\"}"
            )
        );

        var search = AssistantTools.Find("search_bookings")!;
        Assert.Equal("/bookings", AssistantTools.BuildAppLink(search, "{}"));

        var sales = AssistantTools.Find("get_sales_kpis")!;
        Assert.Equal("/dashboard", AssistantTools.BuildAppLink(sales, "{}"));

        Assert.Equal("/bookings", AssistantTools.BuildAppLink(booking, "no-json"));
    }

    [Fact]
    public async Task Handler_HaceTurnoDeCierreSiSeAgotanLasIteraciones()
    {
        var sender = new FakeSender((request, _) => Task.FromResult<object?>(new { ok = true }));
        // 3 turnos con tool (agota MaxToolIterations=3) + cierre stremeado.
        var client = new FakeChatClient(
            "Respuesta final con datos.",
            new LlmTurnResult("Reviso eso.", [new LlmToolCall("c1", "search_suppliers", "{}")]),
            new LlmTurnResult("Sigo revisando.", [new LlmToolCall("c2", "search_suppliers", "{}")]),
            new LlmTurnResult("Casi listo.", [new LlmToolCall("c3", "search_suppliers", "{}")])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Busca proveedores"),
            CancellationToken.None
        );

        Assert.Equal("Respuesta final con datos.", answer.Text);
        Assert.Equal(
            ["search_suppliers", "search_suppliers", "search_suppliers"],
            answer.ToolsUsed
        );
        Assert.Equal(1, client.StreamCalls);
    }

    [Fact]
    public async Task Handler_IgnoresUnknownTool()
    {
        var sender = new FakeSender(
            (request, _) => throw new InvalidOperationException("ISender no debe llamarse")
        );
        var client = new FakeChatClient(
            new LlmTurnResult(null, [new LlmToolCall("c9", "herramienta_inexistente", "{}")]),
            new LlmTurnResult("No puedo hacer eso.", [])
        );
        var handler = CreateHandler(client, sender);

        var answer = await handler.Handle(
            new SendChatMessageQuery([], "Haz algo raro"),
            CancellationToken.None
        );

        Assert.Empty(sender.Sent);
        Assert.Equal("No puedo hacer eso.", answer.Text);
        Assert.Empty(answer.ToolsUsed);
    }
}

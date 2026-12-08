using System.Text.Json;
using Assistant.Application.Assistant;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using Setup.Domain.Context;

namespace Assistant.Application.Assistant.Queries;

public sealed record SendChatMessageQuery(
    IReadOnlyList<LlmMessage> History,
    string UserMessage,
    string? ConversationId = null
) : IRequest<AssistantAnswer>;

public sealed record AssistantAnswer(string Text, IReadOnlyList<string> ToolsUsed);

public sealed class SendChatMessageQueryValidator : AbstractValidator<SendChatMessageQuery>
{
    public SendChatMessageQueryValidator()
    {
        RuleFor(x => x.UserMessage)
            .NotEmpty()
            .WithMessage("El mensaje es requerido.")
            .MaximumLength(2000)
            .WithMessage("El mensaje no puede superar los 2000 caracteres.");
        RuleFor(x => x.History)
            .Must(h => h.Count <= 20)
            .WithMessage("El historial no puede superar los 20 mensajes.");
    }
}

public sealed class SendChatMessageQueryHandler(
    ISender sender,
    IAssistantChatClient client,
    IOptions<AssistantSettings> settings,
    ICurrentUserContext userContext,
    IUserPermissionRepository userPermissions,
    IValidator<SendChatMessageQuery> validator
) : IRequestHandler<SendChatMessageQuery, AssistantAnswer>
{
    private const string SystemPrompt =
        "Eres el asistente de Tourism Hub. Respondes en español, de forma completa y útil: "
        + "desarrolla la respuesta con el detalle relevante, usa listas cuando ayuden y cita siempre las cifras concretas. "
        + "Solo tienes acceso de lectura a través de herramientas: nunca inventes cifras, "
        + "fechas ni nombres; si un dato no viene de una herramienta, dilo. "
        + "Protege los datos personales: muestra DNI, emails o teléfonos solo cuando la pregunta "
        + "sea sobre esa persona concreta; nunca los incluyas en listados. "
        + "Cuando menciones una reserva, cliente, tour, vendedor, proveedor o incidencia concretos, "
        + "incluye su enlace [Ver en app: ...] si lo tienes. "
        + "Usa get_sales_kpis para KPIs de ventas; search_bookings y get_booking_by_id para reservas; "
        + "search_customers y get_customer_by_id para clientes; search_tours, get_tour_by_id y "
        + "get_tour_itinerary para tours e itinerarios; search_sellers para asesores; "
        + "search_payments y search_receivables para cobranzas; search_incidents para incidencias; "
        + "get_exchange_rate para tipos de cambio; search_suppliers para proveedores.";

    public async Task<AssistantAnswer> Handle(SendChatMessageQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var maxIterations =
            settings.Value.MaxToolIterations > 0 ? settings.Value.MaxToolIterations : 3;

        var sessionId = string.IsNullOrWhiteSpace(request.ConversationId)
            ? Guid.NewGuid().ToString("N")
            : request.ConversationId;

        var messages = new List<LlmMessage> { new("system", SystemPrompt) };
        messages.AddRange(request.History.TakeLast(20));
        messages.Add(new LlmMessage("user", request.UserMessage));

        var usedTools = new List<string>();
        string? lastText = null;
        var lastTurnWantedTools = false;
        var executedAnyTool = false;

        IReadOnlySet<string>? permissionKeys = null;
        async Task<bool> HasPermissionAsync(string required)
        {
            if (userContext.AccountId is not { } accountId)
            {
                return false;
            }

            permissionKeys ??= await userPermissions.GetPermissionKeysAsync(accountId, ct);
            return permissionKeys.Contains("*:*") || permissionKeys.Contains(required);
        }

        for (var i = 0; i < maxIterations; i++)
        {
            var turn = await client.GetToolTurnAsync(
                messages,
                AssistantTools.ToolsJson,
                ct,
                sessionId
            );
            lastText = turn.Text;
            lastTurnWantedTools = turn.ToolCalls.Count > 0;
            var executedAny = false;
            var deniedAny = false;

            foreach (var call in turn.ToolCalls)
            {
                var definition = AssistantTools.Find(call.Name);
                if (definition is null)
                {
                    continue;
                }

                if (!await HasPermissionAsync(definition.RequiredPermission))
                {
                    messages.Add(
                        new LlmMessage(
                            "user",
                            $"[Sin acceso: tu rol no tiene el permiso {definition.RequiredPermission}. "
                                + "Pide a un administrador que lo habilite si lo necesitas.]"
                        )
                    );
                    deniedAny = true;
                    continue;
                }

                if (!AssistantTools.TryBuildQuery(call, out var query) || query is null)
                {
                    continue;
                }

                var result = await sender.Send((object)query, ct);
                var link = AssistantTools.BuildAppLink(definition, call.ArgumentsJson);
                messages.Add(
                    new LlmMessage(
                        "user",
                        $"[Resultado de {call.Name}] {ToolResultJson(result)}"
                            + (link is null ? "" : $"\n[Ver en app: {link}]")
                    )
                );
                usedTools.Add(call.Name);
                executedAny = true;
                executedAnyTool = true;
            }

            if (turn.ToolCalls.Count == 0)
            {
                break;
            }

            if (!executedAny && !deniedAny)
            {
                messages.Add(
                    new LlmMessage(
                        "user",
                        "Esas herramientas no existen. Responde con lo que tengas, sin inventar datos."
                    )
                );
            }
        }

        // Si se agotaron las iteraciones con tools pendientes, se pide un turno
        // final sin tools para que el usuario siempre reciba una respuesta con
        // los datos ya reunidos (nunca un "ya lo estoy preparando" huérfano).
        if (lastTurnWantedTools && executedAnyTool)
        {
            var closing = new System.Text.StringBuilder();
            await foreach (var chunk in client.StreamCompletionAsync(messages, ct, sessionId))
            {
                closing.Append(chunk);
            }

            if (closing.Length > 0)
            {
                lastText = closing.ToString();
            }
        }

        return new AssistantAnswer(lastText ?? "No pude elaborar una respuesta.", usedTools);
    }

    private static string ToolResultJson(object? result) => JsonSerializer.Serialize(result);
}

using System.Text.Json;
using Setup.Domain.Actions;
using Setup.Infrastructure.Configuration;

namespace Notifications.Infrastructure.Configuration;

/// <summary>
/// Serializa acciones nuevas con su discriminador y acepta la forma de las acciones
/// históricas persistidas antes de adoptar la configuración polimórfica de System.Text.Json.
/// </summary>
internal static class NotificationActionJson
{
    private static readonly JsonSerializerOptions Options = Jsonb.CreateSerializerOptions();

    public static string Serialize(ClientUserAction value) =>
        JsonSerializer.Serialize<ClientUserAction>(value, Options);

    public static ClientUserAction? Deserialize(string? value)
    {
        if (value is null)
            return null;

        try
        {
            using var document = JsonDocument.Parse(value);
            var action = document.RootElement;

            if (action.ValueKind == JsonValueKind.Null)
                return null;

            if (action.ValueKind != JsonValueKind.Object)
                return null;

            if (action.TryGetProperty("$type", out _))
                return JsonSerializer.Deserialize<ClientUserAction>(value, Options);

            return DeserializeLegacy(action);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static ClientUserAction? DeserializeLegacy(JsonElement action)
    {
        if (TryGetString(action, "Url", out var url))
        {
            TryGetString(action, "Label", out var label);
            return new LinkAction(url, string.IsNullOrWhiteSpace(label) ? "Ver detalle" : label);
        }

        if (
            TryGetString(action, "ApproveEndpoint", out var approveEndpoint)
            && TryGetString(action, "RejectEndpoint", out var rejectEndpoint)
        )
        {
            TryGetString(action, "Body", out var body);
            return new ApprovalAction(approveEndpoint, rejectEndpoint, body);
        }

        // Action es opcional. Un formato histórico desconocido no debe impedir que el
        // usuario vea ni marque como leída toda su bandeja de notificaciones.
        return null;
    }

    private static bool TryGetString(JsonElement source, string name, out string value)
    {
        foreach (var property in source.EnumerateObject())
        {
            if (
                !string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)
                || property.Value.ValueKind != JsonValueKind.String
            )
                continue;

            var candidate = property.Value.GetString();
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                value = candidate;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }
}

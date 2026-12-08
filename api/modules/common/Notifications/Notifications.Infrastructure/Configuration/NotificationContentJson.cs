using System.Text.Json;
using Messaging.Abstractions;
using Setup.Infrastructure.Configuration;

namespace Notifications.Infrastructure.Configuration;

/// <summary>
/// Serializes new message content with its polymorphic discriminator and reads records persisted
/// before the explicit EF Core converter was introduced.
/// </summary>
internal static class NotificationContentJson
{
    private const string UnavailableContent = "Contenido no disponible";
    private static readonly JsonSerializerOptions Options = Jsonb.CreateSerializerOptions();

    public static string Serialize(MessageContent value) =>
        JsonSerializer.Serialize<MessageContent>(value, Options);

    public static MessageContent Deserialize(string value)
    {
        try
        {
            using var document = JsonDocument.Parse(value);
            var content = document.RootElement;

            if (content.ValueKind != JsonValueKind.Object)
                return Unavailable();

            if (HasProperty(content, "$type"))
                return JsonSerializer.Deserialize<MessageContent>(value, Options) ?? Unavailable();

            return DeserializeLegacy(content);
        }
        catch (JsonException)
        {
            return Unavailable();
        }
        catch (NotSupportedException)
        {
            return Unavailable();
        }
    }

    private static MessageContent DeserializeLegacy(JsonElement content)
    {
        // Npgsql serializó los registros anteriores usando el tipo CLR concreto, por lo que no
        // incluyó $type. Estas formas corresponden a los tipos conocidos de MessageContent.
        if (TryGetProperty(content, "Document", out var document))
            return new RichTextContent { Document = document.Clone() };

        if (TryGetString(content, "Title", out var title))
        {
            TryGetString(content, "Description", out var description);
            TryGetString(content, "ActionLabel", out var actionLabel);
            TryGetString(content, "ActionUrl", out var actionUrl);
            TryGetString(content, "Icon", out var icon);

            return new ComposedContent
            {
                Title = title,
                Description = EmptyToNull(description),
                ActionLabel = EmptyToNull(actionLabel),
                ActionUrl = EmptyToNull(actionUrl),
                Icon = EmptyToNull(icon),
            };
        }

        // SimpleContent and MarkdownContent had the same persisted shape before $type. The
        // former is the backwards-compatible fallback because it preserves the user-visible text.
        if (
            TryGetString(content, "Text", out var text)
            || TryGetString(content, "PlainText", out text)
        )
            return new SimpleContent(text);

        return Unavailable();
    }

    private static bool HasProperty(JsonElement source, string name) =>
        TryGetProperty(source, name, out _);

    private static bool TryGetProperty(JsonElement source, string name, out JsonElement value)
    {
        foreach (var property in source.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool TryGetString(JsonElement source, string name, out string value)
    {
        if (
            TryGetProperty(source, name, out var property)
            && property.ValueKind == JsonValueKind.String
        )
        {
            value = property.GetString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(value);
        }

        value = string.Empty;
        return false;
    }

    private static string? EmptyToNull(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static SimpleContent Unavailable() => new(UnavailableContent);
}

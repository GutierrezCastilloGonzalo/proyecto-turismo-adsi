using System.Text.Json;
using Messaging.Abstractions;

namespace Notifications.Infrastructure.Configuration;

/// <summary>
/// Serializa <see cref="MessageContent"/> con discriminador y lee tanto la forma
/// actual como la persistida en jsonb, donde PostgreSQL no garantiza que <c>$type</c>
/// sea la primera propiedad.
/// </summary>
internal static class MessageContentJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        AllowOutOfOrderMetadataProperties = true,
    };

    public static string Serialize(MessageContent value) =>
        JsonSerializer.Serialize<MessageContent>(value, Options);

    public static MessageContent Deserialize(string value)
    {
        try
        {
            using var document = JsonDocument.Parse(value);
            var content = document.RootElement;

            if (content.ValueKind != JsonValueKind.Object)
                return FallbackPlain(value);

            if (HasTypeDiscriminator(content))
            {
                return JsonSerializer.Deserialize<MessageContent>(value, Options)
                    ?? DeserializeLegacy(content);
            }

            return DeserializeLegacy(content);
        }
        catch (JsonException)
        {
            return FallbackPlain(value);
        }
        catch (NotSupportedException)
        {
            try
            {
                using var document = JsonDocument.Parse(value);
                return document.RootElement.ValueKind == JsonValueKind.Object
                    ? DeserializeLegacy(document.RootElement)
                    : FallbackPlain(value);
            }
            catch (JsonException)
            {
                return FallbackPlain(value);
            }
        }
    }

    private static bool HasTypeDiscriminator(JsonElement content)
    {
        foreach (var property in content.EnumerateObject())
        {
            if (property.Name == "$type")
                return true;
        }

        return false;
    }

    private static MessageContent DeserializeLegacy(JsonElement content)
    {
        if (TryGetProperty(content, "Document", out _))
        {
            var document = content.TryGetProperty("Document", out var raw)
                ? JsonSerializer.Deserialize<object>(raw.GetRawText(), Options)
                : null;
            TryGetString(content, "PlainText", out var richPlain);
            TryGetString(content, "Text", out var richText);
            return new RichTextContent
            {
                Document = document ?? new { },
                PlainText = FirstNonEmpty(richPlain, richText),
            };
        }

        if (TryGetString(content, "Title", out var title))
        {
            TryGetString(content, "Description", out var description);
            TryGetString(content, "ActionLabel", out var actionLabel);
            TryGetString(content, "ActionUrl", out var actionUrl);
            TryGetString(content, "Icon", out var icon);
            TryGetString(content, "PlainText", out var composedPlain);
            return new ComposedContent
            {
                Title = title,
                Description = NullIfEmpty(description),
                ActionLabel = NullIfEmpty(actionLabel),
                ActionUrl = NullIfEmpty(actionUrl),
                Icon = NullIfEmpty(icon),
                PlainText = FirstNonEmpty(composedPlain, title),
            };
        }

        if (TryGetString(content, "Text", out var body))
        {
            TryGetString(content, "PlainText", out var simplePlain);
            var text = FirstNonEmpty(simplePlain, body);
            return new SimpleContent(text) { PlainText = text };
        }

        if (TryGetString(content, "PlainText", out var preview))
            return new SimpleContent(preview);

        return FallbackPlain(content.GetRawText());
    }

    private static SimpleContent FallbackPlain(string value) =>
        new(string.IsNullOrWhiteSpace(value) ? string.Empty : value);

    private static bool TryGetProperty(JsonElement source, string name, out JsonElement value)
    {
        foreach (var property in source.EnumerateObject())
        {
            if (!string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                continue;

            value = property.Value;
            return true;
        }

        value = default;
        return false;
    }

    private static bool TryGetString(JsonElement source, string name, out string value)
    {
        if (
            !TryGetProperty(source, name, out var property)
            || property.ValueKind != JsonValueKind.String
        )
        {
            value = string.Empty;
            return false;
        }

        var candidate = property.GetString();
        if (string.IsNullOrWhiteSpace(candidate))
        {
            value = string.Empty;
            return false;
        }

        value = candidate;
        return true;
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }

        return string.Empty;
    }

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}

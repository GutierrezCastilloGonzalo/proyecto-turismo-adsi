using System.Text.Json.Serialization;

namespace Messaging.Abstractions;

/// <summary>
/// Polymorphic VO for notification/message content. Used for both transport
/// (SignalR) and persistence (jsonb). Each subtype declares which
/// <see cref="NotificationChannels"/> it supports via <see cref="SupportedChannels"/>.
/// </summary>
[JsonDerivedType(typeof(SimpleContent), "simple")]
[JsonDerivedType(typeof(ComposedContent), "composed")]
[JsonDerivedType(typeof(MarkdownContent), "markdown")]
[JsonDerivedType(typeof(RichTextContent), "richtext")]
public abstract record MessageContent
{
    /// <summary>Plain text preview — always available for listings, search, toasts, email fallback.</summary>
    public abstract string PlainText { get; init; }

    /// <summary>Channels this content type can be delivered through.</summary>
    [JsonIgnore]
    public abstract NotificationChannels SupportedChannels { get; }
}

/// <summary>Plain text (80% of cases). Supported by all channels.</summary>
public sealed record SimpleContent(string Text) : MessageContent
{
    public override string PlainText { get; init; } = Text;

    [JsonIgnore]
    public override NotificationChannels SupportedChannels =>
        NotificationChannels.Toast
        | NotificationChannels.Persistent
        | NotificationChannels.Push
        | NotificationChannels.Email
        | NotificationChannels.Sound;
}

/// <summary>Structured notification with title, description, and optional action button.</summary>
public sealed record ComposedContent : MessageContent
{
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? ActionLabel { get; init; }
    public string? ActionUrl { get; init; }
    public string? Icon { get; init; }

    public override string PlainText { get; init; } = null!;

    [JsonIgnore]
    public override NotificationChannels SupportedChannels =>
        NotificationChannels.Toast
        | NotificationChannels.Persistent
        | NotificationChannels.Push
        | NotificationChannels.Email;
}

/// <summary>Markdown text. Backend composes, frontend renders with react-markdown.</summary>
public sealed record MarkdownContent : MessageContent
{
    public required string Text { get; init; }
    public override string PlainText { get; init; } = null!;

    [JsonIgnore]
    public override NotificationChannels SupportedChannels =>
        NotificationChannels.Toast | NotificationChannels.Persistent | NotificationChannels.Email;
}

/// <summary>
/// ProseMirror JSON document. Created from the frontend (Tiptap editor)
/// for chatter notes and rich user-composed content.
/// </summary>
public sealed record RichTextContent : MessageContent
{
    public required object Document { get; init; }
    public override string PlainText { get; init; } = null!;

    [JsonIgnore]
    public override NotificationChannels SupportedChannels =>
        NotificationChannels.Toast | NotificationChannels.Persistent;
}

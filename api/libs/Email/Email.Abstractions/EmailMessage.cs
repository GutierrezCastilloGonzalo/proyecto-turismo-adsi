namespace Email.Abstractions;

public sealed record EmailMessage(
    string To,
    string Subject,
    string Body,
    bool IsHtml = true,
    IReadOnlyList<EmailAttachment>? Attachments = null,
    string? PlainTextBody = null
);

public sealed record EmailAttachment(string FileName, byte[] Content, string ContentType);

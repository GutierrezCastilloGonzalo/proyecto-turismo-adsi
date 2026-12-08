using Email.Abstractions;
using Markdig;
using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Microsoft.Extensions.Logging;

namespace Messaging.Infrastructure.Channels;

/// <summary>
/// Envía notificaciones de correo vía <see cref="IEmailSender"/>.
/// </summary>
public sealed class EmailChannelStrategy(
    IEmailSender emailSender,
    IAccountEmailResolver emailResolver,
    ILogger<EmailChannelStrategy> logger
) : INotificationChannelStrategy
{
    public NotificationChannels Channel => NotificationChannels.Email;

    public async Task SendAsync(
        Recipient recipient,
        ResolvedAudience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    )
    {
        if (audience.Groups.Count == 0)
            return;

        var accountIds = new List<Guid>();
        foreach (var group in audience.Groups)
        {
            if (group.StartsWith("user:") && Guid.TryParse(group[5..], out var id))
                accountIds.Add(id);
        }

        if (accountIds.Count == 0)
            return;

        var emails = await emailResolver.ResolveEmailsAsync(accountIds, ct);
        if (emails.Count == 0)
            return;

        var brandName = "Tourism Hub";
        var (subject, body) = BuildEmail(recipient, brandName);

        foreach (var email in emails)
        {
            try
            {
                await emailSender.SendAsync(
                    new EmailMessage(email, subject, body, IsHtml: true),
                    ct
                );
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to send email notification to {Email}", email);
            }
        }
    }

    private static (string Subject, string Body) BuildEmail(Recipient recipient, string brandName)
    {
        var fallbackSubject = $"{brandName} — Notificación";
        return recipient.Content switch
        {
            SimpleContent simple => (fallbackSubject, WrapHtml(simple.Text, brandName)),
            ComposedContent composed => (
                composed.Title,
                WrapHtml(
                    $"<h2>{composed.Title}</h2>"
                        + (composed.Description is not null ? $"<p>{composed.Description}</p>" : "")
                        + (
                            composed.ActionUrl is not null
                                ? $"<p><a href=\"{composed.ActionUrl}\">{composed.ActionLabel ?? "Ver detalle"}</a></p>"
                                : ""
                        ),
                    brandName
                )
            ),
            MarkdownContent md => (fallbackSubject, WrapHtml(Markdown.ToHtml(md.Text), brandName)),
            _ => (fallbackSubject, WrapHtml(recipient.Content.PlainText, brandName)),
        };
    }

    private static string WrapHtml(string content, string brandName) =>
        $"""
            <div style="font-family: sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
                {content}
                <hr style="margin-top: 30px; border: none; border-top: 1px solid #eee;" />
                <p style="font-size: 12px; color: #999;">Este correo fue enviado automáticamente por {brandName}.</p>
            </div>
            """;
}

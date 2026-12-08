using Email.Abstractions;
using MimeKit;

namespace Email.Infrastructure;

internal static class EmailMessageFactory
{
    internal static MimeMessage Create(EmailSettings settings, EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(message);

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;

        var bodyBuilder = new BodyBuilder();
        if (message.IsHtml)
        {
            bodyBuilder.HtmlBody = message.Body;
            bodyBuilder.TextBody = message.PlainTextBody;
        }
        else
            bodyBuilder.TextBody = message.Body;

        if (message.Attachments is not null)
        {
            foreach (var attachment in message.Attachments)
            {
                bodyBuilder.Attachments.Add(
                    attachment.FileName,
                    attachment.Content,
                    ContentType.Parse(attachment.ContentType)
                );
            }
        }

        mime.Body = bodyBuilder.ToMessageBody();
        return mime;
    }
}

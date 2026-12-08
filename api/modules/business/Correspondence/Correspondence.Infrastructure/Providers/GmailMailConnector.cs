using System.Text.RegularExpressions;
using Correspondence.Application;
using Correspondence.Domain.Enums;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;

namespace Correspondence.Infrastructure.Providers;

/// <summary>
/// Única implementación hoy de <see cref="IMailProviderConnector"/>: Gmail por IMAP+SMTP con
/// autenticación básica (contraseña de aplicación). Outlook/M365 exige OAuth2 (XOAUTH2) — ver
/// docs/correspondence.md antes de agregar un segundo conector.
/// </summary>
internal sealed class GmailMailConnector(IOptions<CorrespondenceOptions> options)
    : IMailProviderConnector
{
    public async Task TestConnectionAsync(
        string emailAddress,
        string appPassword,
        CancellationToken ct = default
    )
    {
        using var client = new ImapClient();
        await ConnectImapAsync(client, emailAddress, appPassword, ct);
        // MailKit anota Inbox como nullable porque recién existe tras conectar y autenticar,
        // que es justo lo que acaba de hacer ConnectImapAsync.
        await client.Inbox!.OpenAsync(FolderAccess.ReadOnly, ct);
        await client.DisconnectAsync(true, ct);
    }

    public async Task<string> SendAsync(
        string emailAddress,
        string appPassword,
        string toAddress,
        string subject,
        string bodyText,
        string? bodyHtml,
        string? inReplyTo,
        IReadOnlyList<string>? references,
        CancellationToken ct = default
    )
    {
        var message = new MimeMessage();
        message.MessageId = MimeUtils.GenerateMessageId();
        message.From.Add(MailboxAddress.Parse(emailAddress));
        message.To.Add(MailboxAddress.Parse(toAddress));
        message.Subject = subject;
        if (!string.IsNullOrWhiteSpace(inReplyTo))
            message.InReplyTo = inReplyTo;
        if (references is { Count: > 0 })
        {
            foreach (var reference in references)
                message.References.Add(reference);
        }

        var builder = new BodyBuilder { TextBody = bodyText };
        if (!string.IsNullOrWhiteSpace(bodyHtml))
            builder.HtmlBody = bodyHtml;
        message.Body = builder.ToMessageBody();

        using var client = new SmtpClient { Timeout = options.Value.SmtpTimeoutSeconds * 1_000 };
        await client.ConnectAsync(
            options.Value.Gmail.SmtpHost,
            options.Value.Gmail.SmtpPort,
            SecureSocketOptions.StartTls,
            ct
        );
        try
        {
            await client.AuthenticateAsync(emailAddress, appPassword, ct);
            await client.SendAsync(message, ct);
        }
        finally
        {
            if (client.IsConnected)
                await client.DisconnectAsync(true, ct);
        }

        return message.MessageId;
    }

    public async Task<FetchedMailBatch> FetchNewMessagesAsync(
        string emailAddress,
        string appPassword,
        uint? sinceUid,
        CancellationToken ct = default
    )
    {
        using var client = new ImapClient();
        await ConnectImapAsync(client, emailAddress, appPassword, ct);
        var inbox = client.Inbox!;
        await inbox.OpenAsync(FolderAccess.ReadOnly, ct);

        if (inbox.Count == 0)
        {
            await client.DisconnectAsync(true, ct);
            return new FetchedMailBatch(sinceUid, []);
        }

        // Sin cursor previo: solo traemos los más recientes para no importar todo el historial.
        var startUid = sinceUid.HasValue
            ? sinceUid.Value + 1
            : await ResolveInitialStartUidAsync(
                inbox,
                options.Value.MaxMessagesPerMailboxPerPoll,
                ct
            );

        var uids = await inbox.SearchAsync(
            SearchQuery.Uids(new UniqueIdRange(new UniqueId(startUid), UniqueId.MaxValue)),
            ct
        );
        if (uids.Count == 0)
        {
            await client.DisconnectAsync(true, ct);
            return new FetchedMailBatch(sinceUid, []);
        }

        var capped = uids.OrderBy(x => x.Id)
            .Take(options.Value.MaxMessagesPerMailboxPerPoll)
            .ToList();

        // Una sola llamada IMAP batched para las labels de Gmail (categoría) de todo el lote,
        // aparte del loop de abajo que ya trae el cuerpo completo mensaje por mensaje — evita
        // una llamada extra por mensaje solo para esto.
        var summaries = await inbox.FetchAsync(
            capped,
            MessageSummaryItems.GMailLabels | MessageSummaryItems.UniqueId,
            ct
        );
        var categoryByUid = summaries.ToDictionary(
            s => s.UniqueId.Id,
            s => ResolveCategory(s.GMailLabels)
        );

        var fetched = new List<FetchedMailMessage>(capped.Count);
        uint highestUid = sinceUid ?? 0;

        foreach (var uid in capped)
        {
            ct.ThrowIfCancellationRequested();
            var mime = await inbox.GetMessageAsync(uid, ct);
            var category = categoryByUid.GetValueOrDefault(uid.Id, EmailCategory.Primary);
            fetched.Add(ToFetchedMessage(uid, mime, category));
            if (uid.Id > highestUid)
                highestUid = uid.Id;
        }

        await client.DisconnectAsync(true, ct);
        return new FetchedMailBatch(highestUid, fetched);
    }

    private static async Task<uint> ResolveInitialStartUidAsync(
        IMailFolder inbox,
        int maxMessages,
        CancellationToken ct
    )
    {
        var summaries = await inbox.FetchAsync(
            Math.Max(0, inbox.Count - maxMessages),
            -1,
            MessageSummaryItems.UniqueId,
            ct
        );
        var ids = summaries.Select(x => x.UniqueId.Id).ToList();
        return ids.Count == 0 ? 1u : ids.Min();
    }

    /// <summary>
    /// Traduce las labels crudas de Gmail (<c>X-GM-LABELS</c>) a una categoría. Gmail nunca pone
    /// más de un <c>CATEGORY_*</c> a la vez, así que no hay que resolver prioridad — solo
    /// detectar cuál (si alguna) está presente. Ausencia total de <c>CATEGORY_*</c> es Principal;
    /// <c>CATEGORY_PERSONAL</c> es el nombre interno de Principal pero casi nunca aparece
    /// explícito, así que también se cubre por el fallback.
    /// </summary>
    private static EmailCategory ResolveCategory(IEnumerable<string>? gmailLabels)
    {
        if (gmailLabels is null)
            return EmailCategory.Primary;

        foreach (var label in gmailLabels)
        {
            switch (label)
            {
                case "CATEGORY_SOCIAL":
                    return EmailCategory.Social;
                case "CATEGORY_PROMOTIONS":
                    return EmailCategory.Promotions;
                case "CATEGORY_UPDATES":
                    return EmailCategory.Updates;
                case "CATEGORY_FORUMS":
                    return EmailCategory.Forums;
                case "CATEGORY_PERSONAL":
                    return EmailCategory.Primary;
            }
        }

        return EmailCategory.Primary;
    }

    private static FetchedMailMessage ToFetchedMessage(
        UniqueId uid,
        MimeMessage mime,
        EmailCategory category
    )
    {
        var textBody = StripQuotedReply(ResolvePlainTextBody(mime));
        var from = mime.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty;
        var to = mime.To.Mailboxes.FirstOrDefault()?.Address ?? string.Empty;
        var attachments = new List<FetchedMailAttachment>();
        foreach (var entity in mime.Attachments)
        {
            if (entity is not MimePart part)
                continue;

            using var stream = new MemoryStream();
            part.Content?.DecodeTo(stream);
            attachments.Add(
                new FetchedMailAttachment(
                    part.FileName ?? "adjunto",
                    part.ContentType.MimeType,
                    stream.ToArray()
                )
            );
        }

        return new FetchedMailMessage(
            uid.Id,
            string.IsNullOrWhiteSpace(mime.MessageId) ? $"generated:{uid.Id}" : mime.MessageId,
            mime.InReplyTo,
            mime.References?.ToList() ?? [],
            from,
            to,
            string.IsNullOrWhiteSpace(mime.Subject) ? "(sin asunto)" : mime.Subject,
            textBody,
            mime.HtmlBody,
            mime.Date,
            attachments,
            category
        );
    }

    /// <summary>
    /// Correos HTML-only (comunes en respuestas de Gmail y newsletters) no tienen
    /// TextBody — MimeKit devuelve null. EmailMessage.BodyText es obligatorio, así que
    /// se deriva del HTML acá, en el límite con el sistema externo, en vez de relajar
    /// la invariante de dominio.
    /// </summary>
    private static string ResolvePlainTextBody(MimeMessage mime)
    {
        if (!string.IsNullOrWhiteSpace(mime.TextBody))
            return mime.TextBody;

        if (!string.IsNullOrWhiteSpace(mime.HtmlBody))
        {
            var converted = StripHtml(mime.HtmlBody);
            if (!string.IsNullOrWhiteSpace(converted))
                return converted;
        }

        return "(sin contenido de texto)";
    }

    /// <summary>
    /// Conversión aproximada, no un renderer de HTML: alcanza para tener algo legible
    /// como BodyText cuando el correo solo trae HTML (MimeKit no ofrece HTML→texto,
    /// solo el sentido inverso).
    /// </summary>
    private static string StripHtml(string html)
    {
        var withoutScripts = Regex.Replace(
            html,
            "<(script|style)[^>]*>.*?</\\1>",
            string.Empty,
            RegexOptions.Singleline | RegexOptions.IgnoreCase
        );
        var withBreaks = Regex.Replace(
            withoutScripts,
            "<(br|/p|/div|/tr)\\s*/?>",
            "\n",
            RegexOptions.IgnoreCase
        );
        var withoutTags = Regex.Replace(withBreaks, "<[^>]+>", string.Empty);
        var decoded = System.Net.WebUtility.HtmlDecode(withoutTags);
        var collapsed = Regex.Replace(decoded, "[ \t]+", " ");
        collapsed = Regex.Replace(collapsed, "\n{3,}", "\n\n");
        return collapsed.Trim();
    }

    /// <summary>
    /// Gmail (y la mayoría de webmails) antepone la cola citada del mensaje anterior a cada
    /// respuesta ("El {fecha}, &lt;correo&gt; escribió:" / "On {date}, {name} wrote:", seguido
    /// de líneas "&gt; ..."). Esa cola ya está en la app como el mensaje anterior del mismo
    /// hilo — mostrarla de nuevo dentro del texto nuevo es ruido. Heurística best-effort (ES/EN,
    /// que son los idiomas esperados en este producto): corta todo desde la primera línea que
    /// termina en "escribió:"/"wrote:". Si eso deja el texto vacío (mensaje que es pura cita,
    /// caso raro), se conserva el original en vez de mostrar una burbuja vacía.
    /// </summary>
    private static readonly Regex QuoteHeaderPattern = new(
        @"(?m)^.*\b(escribió|wrote):[ \t]*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    private static string StripQuotedReply(string text)
    {
        var match = QuoteHeaderPattern.Match(text);
        if (!match.Success)
            return text;

        var truncated = text[..match.Index].TrimEnd();
        return string.IsNullOrWhiteSpace(truncated) ? text : truncated;
    }

    private async Task ConnectImapAsync(
        ImapClient client,
        string emailAddress,
        string appPassword,
        CancellationToken ct
    )
    {
        client.Timeout = options.Value.ImapTimeoutSeconds * 1_000;
        await client.ConnectAsync(
            options.Value.Gmail.ImapHost,
            options.Value.Gmail.ImapPort,
            SecureSocketOptions.SslOnConnect,
            ct
        );
        await client.AuthenticateAsync(emailAddress, appPassword, ct);
    }
}

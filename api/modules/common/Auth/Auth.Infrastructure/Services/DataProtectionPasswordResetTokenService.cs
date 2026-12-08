using System.Security.Cryptography;
using System.Text;
using Auth.Application.Options;
using Auth.Application.Services;
using Auth.Domain.Entities;
using EmailDelivery.Application;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Auth.Infrastructure.Services;

public sealed class DataProtectionPasswordResetTokenService(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<AuthOptions> options
) : IPasswordResetTokenService
{
    private const string Purpose = "Auth.PasswordReset.v2";
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string Create(Account account)
    {
        var normalizedEmail = account.Email.Trim().ToLowerInvariant();
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        account.SetPasswordResetNonce(nonce);
        var expires = DateTimeOffset.UtcNow.AddHours(options.Value.PasswordResetTokenLifetimeHours);
        var payload = $"{account.Id:N}|{normalizedEmail}|{expires.UtcTicks}|{nonce}";
        return _protector.Protect(payload);
    }

    public bool TryValidate(string email, string token, out Guid accountId, out string nonce)
    {
        accountId = Guid.Empty;
        nonce = string.Empty;
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email))
            return false;

        string payload;
        try
        {
            payload = _protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return false;
        }

        var parts = payload.Split('|', 4);
        if (parts.Length != 4)
            return false;

        if (!Guid.TryParseExact(parts[0], "N", out accountId))
            return false;

        var tokenEmail = parts[1];
        if (!string.Equals(tokenEmail, email.Trim().ToLowerInvariant(), StringComparison.Ordinal))
            return false;

        if (!long.TryParse(parts[2], out var ticks))
            return false;

        var expires = new DateTimeOffset(ticks, TimeSpan.Zero);
        if (DateTimeOffset.UtcNow > expires)
            return false;

        nonce = parts[3];
        return !string.IsNullOrWhiteSpace(nonce);
    }
}

public sealed class PasswordResetEmailSender(Email.Abstractions.IEmailSender emailSender)
    : IPasswordResetEmailSender
{
    public Task SendResetLinkAsync(string toEmail, string resetLink, CancellationToken ct = default)
    {
        var body = new StringBuilder()
            .Append("<p>Recibimos una solicitud para restablecer tu contraseña.</p>")
            .Append("<p><a href=\"")
            .Append(System.Net.WebUtility.HtmlEncode(resetLink))
            .Append("\">Restablecer contraseña</a></p>")
            .Append("<p>Si no solicitaste esto, ignora este mensaje.</p>")
            .ToString();

        return emailSender.SendAsync(
            new Email.Abstractions.EmailMessage(
                toEmail,
                "Restablecer contraseña",
                body,
                IsHtml: true
            ),
            ct
        );
    }
}

public sealed class WelcomeEmailSender(IEmailOutbox outbox) : IWelcomeEmailSender
{
    public Task SendWelcomeAsync(
        string toEmail,
        string displayName,
        Guid accountId,
        CancellationToken ct = default
    )
    {
        var safeDisplayName = System.Net.WebUtility.HtmlEncode(displayName);
        var htmlBody = $"""
            <div style="font-family: sans-serif; max-width: 600px; margin: 0 auto; padding: 32px; background: #f9fafb; border-radius: 8px;">
              <div style="background: #ffffff; border-radius: 8px; padding: 32px; box-shadow: 0 1px 3px rgba(0,0,0,0.08);">
                <h1 style="margin: 0 0 8px 0; font-size: 24px; color: #111827;">¡Bienvenido a Tourism Hub, {safeDisplayName}!</h1>
                <p style="margin: 0 0 24px 0; font-size: 16px; color: #6b7280;">Tu cuenta ha sido creada exitosamente.</p>
                <p style="margin: 0 0 16px 0; font-size: 15px; color: #374151;">
                  Ya puedes iniciar sesión con tu correo electrónico y la contraseña que te fue asignada.
                  Si tienes algún problema para acceder, no dudes en contactarnos.
                </p>
                <p style="margin: 32px 0 0 0; font-size: 12px; color: #9ca3af;">
                  Este correo fue enviado automáticamente por Tourism Hub. Por favor, no respondas a este mensaje.
                </p>
              </div>
            </div>
            """;

        var plainBody =
            $"¡Bienvenido a Tourism Hub, {displayName}! Tu cuenta ha sido creada exitosamente.";

        outbox.Enqueue(
            new EmailDelivery.Application.EmailDeliveryRequest(
                DeduplicationKey: $"welcome:{toEmail}",
                Recipient: toEmail,
                Subject: "¡Bienvenido a Tourism Hub!",
                HtmlBody: htmlBody,
                PlainTextBody: plainBody,
                Context: new EmailDelivery.Application.EmailDeliveryContext(
                    BranchId: accountId,
                    MessageTypeCode: "ACCOUNT_WELCOME",
                    MessageTypeLabel: "Bienvenida de cuenta",
                    RelatedEntityType: "Account",
                    RelatedEntityId: accountId
                )
            )
        );

        return Task.CompletedTask;
    }
}

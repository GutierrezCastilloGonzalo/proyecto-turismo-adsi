using Email.Abstractions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Email.Infrastructure;

internal sealed class SmtpEmailSender(
    IOptions<EmailSettings> emailSettings,
    ILogger<SmtpEmailSender> logger
) : IEmailSender
{
    private readonly EmailSettings _settings = emailSettings.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var mime = EmailMessageFactory.Create(_settings, message);

        using var client = new SmtpClient();
        client.Timeout = checked(_settings.TimeoutSeconds * 1_000);

        try
        {
            var socketOptions = _settings.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            await client.ConnectAsync(
                _settings.Host,
                _settings.Port,
                socketOptions,
                cancellationToken
            );

            if (_settings.UseAuthentication)
            {
                await client.AuthenticateAsync(
                    _settings.Username,
                    _settings.Password,
                    cancellationToken
                );
            }

            await client.SendAsync(mime, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error SMTP al entregar un correo.");
            throw;
        }
        finally
        {
            if (client.IsConnected)
                await client.DisconnectAsync(true, cancellationToken);
        }
    }
}

using Correspondence.Application;
using Correspondence.Domain.Enums;

namespace Correspondence.Infrastructure.Providers;

/// <summary>
/// Hoy solo resuelve Gmail. Agregar Outlook: nuevo <c>case MailProvider.Outlook</c> +
/// <c>OutlookMailConnector</c> (OAuth2/XOAUTH2) — ver docs/correspondence.md.
/// </summary>
internal sealed class MailProviderConnectorFactory(GmailMailConnector gmailConnector)
    : IMailProviderConnectorFactory
{
    public IMailProviderConnector Resolve(MailProvider provider) =>
        provider switch
        {
            MailProvider.Gmail => gmailConnector,
            _ => throw new NotSupportedException(
                $"El proveedor de correo '{provider}' todavía no está soportado."
            ),
        };
}

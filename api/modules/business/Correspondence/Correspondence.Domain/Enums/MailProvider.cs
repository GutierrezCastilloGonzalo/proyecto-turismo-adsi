namespace Correspondence.Domain.Enums;

/// <summary>
/// Proveedor de correo del buzón conectado. Hoy solo Gmail (IMAP/SMTP con contraseña de
/// aplicación). Outlook/M365 requiere OAuth2 (XOAUTH2) — ver docs/correspondence.md.
/// </summary>
public enum MailProvider
{
    Gmail = 0,
}

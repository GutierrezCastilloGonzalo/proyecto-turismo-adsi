using System.ComponentModel.DataAnnotations;

namespace Correspondence.Infrastructure;

/// <summary>
/// Configuración fija por despliegue (no por usuario): host/puerto IMAP+SMTP de Gmail y
/// los tiempos del watcher IMAP IDLE. La credencial (correo + contraseña de aplicación)
/// es siempre por usuario y vive en <c>MailboxAccount</c>, nunca aquí.
/// </summary>
public sealed class CorrespondenceOptions
{
    public const string SectionName = "Correspondence";

    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Cada cuánto renovar el IDLE proactivamente. Gmail lo corta solo a los ~29 min, pero el
    /// valor por defecto es bastante más corto que eso a propósito: el push de IDLE de Gmail
    /// no es 100% confiable en conexiones largas (aviso puede llegar tarde o no llegar) y esto
    /// acota el peor caso — si se pierde un aviso, como mucho se tarda esto en notar el correo
    /// nuevo en el próximo re-IDLE, en vez de hasta ~29 min. Sigue siendo una conexión IMAP
    /// contra Gmail, no una consulta a la base de datos propia.
    /// </summary>
    [Range(1, 28)]
    public int IdleRefreshMinutes { get; init; } = 5;

    /// <summary>Espera antes de reintentar tras una conexión IDLE caída.</summary>
    [Range(1, 600)]
    public int ReconnectBackoffSeconds { get; init; } = 15;

    [Range(1, 100)]
    public int MaxMessagesPerMailboxPerPoll { get; init; } = 25;

    [Range(1, 600)]
    public int ImapTimeoutSeconds { get; init; } = 30;

    [Range(1, 600)]
    public int SmtpTimeoutSeconds { get; init; } = 30;

    public GmailOptions Gmail { get; init; } = new();
}

public sealed class GmailOptions
{
    [Required]
    public string ImapHost { get; init; } = "imap.gmail.com";

    [Range(1, 65_535)]
    public int ImapPort { get; init; } = 993;

    [Required]
    public string SmtpHost { get; init; } = "smtp.gmail.com";

    [Range(1, 65_535)]
    public int SmtpPort { get; init; } = 587;
}

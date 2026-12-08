using System.ComponentModel.DataAnnotations;

namespace Email.Infrastructure;

public sealed class EmailSettings
{
    public const string SectionName = "EmailSettings";

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string SenderName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string SenderEmail { get; set; } = string.Empty;

    /// <summary>
    /// Usar STARTTLS al conectar (recomendado en staging/prod). Desactivar para SMTP local sin TLS.
    /// </summary>
    public bool UseStartTls { get; set; } = true;

    /// <summary>
    /// Autenticar con Username/Password. Desactivar solo para sinks SMTP de prueba locales.
    /// </summary>
    public bool UseAuthentication { get; set; } = true;

    [Range(1, 600)]
    public int TimeoutSeconds { get; set; } = 30;
}

using System.ComponentModel.DataAnnotations;

namespace Auth.Application.Options;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    [Required]
    [MinLength(1)]
    public string FrontendUrl { get; set; } = "http://localhost:3000";

    [Range(1, 72)]
    public int PasswordResetTokenLifetimeHours { get; set; } = 1;

    // Seguro por defecto: el Bearer legacy (GUID de sesión como token) está
    // deshabilitado salvo activación explícita en configuración (solo dev).
    public bool AllowLegacySessionBearer { get; set; } = false;

    [Range(5, 120)]
    public int AccessTokenLifetimeMinutes { get; set; } = 30;

    [Range(1, 90)]
    public int RefreshTokenLifetimeDays { get; set; } = 14;

    // NOTA: RequireCsrf se eliminó (flag muerto, 0 consumidores en C#).
    // Las claves "RequireCsrf" que aún existan en appsettings.*.json las ignora
    // el binder y las limpia T3; no reintroducir el flag sin consumidor real.
}

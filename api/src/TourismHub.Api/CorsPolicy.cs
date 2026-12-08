using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace TourismHub.Api;

// Resuelve Cors:AllowedOrigins y falla rápido en entornos productivos si no hay
// orígenes configurados, para no caer en AllowAnyOrigin silencioso.
public static class CorsPolicy
{
    public static string[] ResolveAllowedOrigins(
        IConfiguration configuration,
        IHostEnvironment environment
    )
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        if (allowedOrigins.Length == 0 && (environment.IsProduction() || environment.IsStaging()))
            throw new InvalidOperationException(
                "CORS: 'Cors:AllowedOrigins' está vacío en entorno "
                    + environment.EnvironmentName
                    + ". Configura los orígenes permitidos; AllowAnyOrigin no está permitido fuera de Development."
            );

        return allowedOrigins;
    }
}

namespace IdentityLookup.Domain.Exceptions;

/// <summary>
/// Se lanza cuando TODAS las fuentes externas configuradas para resolver un documento
/// (RENIEC/eldni.com para DNI, SUNAT/API Peru para RUC) fallan por un problema de
/// infraestructura (timeout, error de red, 5xx) — a diferencia de un documento
/// genuinamente no encontrado, donde al menos una fuente respondió de forma definitiva
/// que no hay datos. Se distingue de <see cref="DomainException"/> para que
/// GlobalExceptionHandler pueda mapearla a HTTP 503 en vez de 422, dejando claro al
/// cliente que debe reintentar en vez de asumir que el número de documento es inválido.
/// </summary>
public class ExternalServiceUnavailableException(string message, string? title = null)
    : Exception(message)
{
    public string? Title { get; } = title;
}

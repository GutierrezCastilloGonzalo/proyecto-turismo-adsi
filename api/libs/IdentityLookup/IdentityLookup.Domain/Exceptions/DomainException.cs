using System.Net;

namespace IdentityLookup.Domain.Exceptions;

public class DomainException(
    string message,
    HttpStatusCode? statusCode = null,
    string? title = null
) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
    public string? Title { get; } = title;

    public static void ThrowIf(bool condition, string message, string? title = null)
    {
        if (condition)
            throw new DomainException(message, null, title);
    }
}

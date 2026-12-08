using System.ComponentModel.DataAnnotations;

namespace IdentityLookup.Infrastructure.Services;

public class ApiPeruSettings
{
    public const string SectionName = "ApiPeru";

    [Required]
    public string BaseUrl { get; set; } = string.Empty;

    public string? Token { get; set; }

    /// <summary>
    /// Builds a provider URL. The legacy <c>https://apiperu.dev</c> host exposes the same
    /// endpoints under <c>/api</c>; the recommended <c>https://api.apiperu.dev</c> host does not.
    /// </summary>
    public string BuildEndpoint(string path)
    {
        var root = BaseUrl.TrimEnd('/');
        if (
            Uri.TryCreate(root, UriKind.Absolute, out var baseUri)
            && string.Equals(baseUri.Host, "apiperu.dev", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(baseUri.AbsolutePath.Trim('/'))
        )
        {
            root += "/api";
        }

        return $"{root}/{path.TrimStart('/')}";
    }
}

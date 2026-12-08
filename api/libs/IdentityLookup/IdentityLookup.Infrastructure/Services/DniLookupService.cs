using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IdentityLookup.Infrastructure.Services;

public class DniLookupService(
    HttpClient httpClient,
    IOptions<ApiPeruSettings> settings,
    ILogger<DniLookupService> logger
) : IDniLookupService
{
    private readonly ApiPeruSettings _settings = settings.Value;

    /// <summary>
    /// Obtiene los datos de una persona por DNI.
    /// Intenta con API Peru primero, luego scraping de eldni.com como fallback.
    /// </summary>
    public async Task<DniLookupResult?> FetchNameByDniAsync(
        string dni,
        CancellationToken ct = default
    )
    {
        // 1) Intentar API Peru
        var apiPeruUnavailable = false;
        try
        {
            var result = await FetchFromApiPeruAsync(dni, ct);
            if (result is not null)
            {
                logger.LogInformation("DNI {Dni} resuelto via API Peru", dni);
                return result;
            }
        }
        catch (Exception ex)
        {
            apiPeruUnavailable = true;
            logger.LogWarning(
                ex,
                "API Peru falló para DNI {Dni}, intentando scraping como fallback",
                dni
            );
        }

        // 2) Fallback: scraping eldni.com
        var eldniUnavailable = false;
        try
        {
            var result = await ScrapeDniFromEldniAsync(dni, ct);
            if (result is not null)
            {
                logger.LogInformation("DNI {Dni} resuelto via scraping eldni.com", dni);
                return result;
            }
        }
        catch (Exception ex)
        {
            eldniUnavailable = true;
            logger.LogWarning(ex, "Scraping eldni.com también falló para DNI {Dni}", dni);
        }

        // Si TODAS las fuentes configuradas fallaron por un problema de infraestructura
        // (timeout, red, 5xx) — a diferencia de una respuesta limpia de "no encontrado" —
        // se distingue explícitamente para no devolver el mismo 422 que un DNI inválido.
        if (apiPeruUnavailable && eldniUnavailable)
        {
            throw new ExternalServiceUnavailableException(
                $"No se pudo verificar el DNI {dni}: RENIEC/API Peru y eldni.com no están "
                    + "disponibles en este momento."
            );
        }

        return null;
    }

    // ── API Peru ──

    private async Task<DniLookupResult?> FetchFromApiPeruAsync(string dni, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_settings.Token))
        {
            logger.LogWarning("Token de API Peru no configurado");
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.BuildEndpoint("dni"));
        request.Headers.Add("Accept", "application/json");
        request.Headers.Add("Authorization", $"Bearer {_settings.Token}");
        request.Content = JsonContent.Create(new { dni });

        using var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogDebug("API Peru no encontró información para la consulta de DNI.");
            return null;
        }
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("API Peru DNI retornó {Status}", response.StatusCode);
            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<ApiPeruDniResponse>(ct);
        if (result is not { Success: true } || string.IsNullOrWhiteSpace(result.Data?.FullName))
            return null;

        return new DniLookupResult(
            Dni: dni,
            Names: CapitalizeWords(result.Data.Nombres ?? string.Empty),
            PaternalSurname: CapitalizeWords(result.Data.ApellidoPaterno ?? string.Empty),
            MaternalSurname: CapitalizeWords(result.Data.ApellidoMaterno ?? string.Empty),
            FullName: CapitalizeWords(result.Data.FullName)
        );
    }

    // ── Scraping eldni.com ──

    private async Task<DniLookupResult?> ScrapeDniFromEldniAsync(string dni, CancellationToken ct)
    {
        const string url = "https://eldni.com/pe/buscar-datos-por-dni";

        // GET página inicial para obtener CSRF token y cookies
        using var getRequest = new HttpRequestMessage(HttpMethod.Get, url);
        getRequest.Headers.Add("Accept", "text/html");
        getRequest.Headers.Add(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
        );

        using var getResponse = await httpClient.SendAsync(getRequest, ct);
        if (getResponse.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogDebug(
                "La página de consulta de eldni.com devolvió 404; se omite el fallback."
            );
            return null;
        }
        if (!getResponse.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Error al obtener página inicial de eldni.com: {getResponse.StatusCode}"
            );

        var html = await getResponse.Content.ReadAsStringAsync(ct);
        var csrfToken = ExtractCsrfToken(html);
        var cookies = ExtractCookies(getResponse);

        // POST con DNI
        using var postRequest = new HttpRequestMessage(HttpMethod.Post, url);
        postRequest.Headers.Add("Accept", "text/html");
        postRequest.Headers.Add("Referer", url);
        postRequest.Headers.Add(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
        );
        if (!string.IsNullOrEmpty(cookies))
            postRequest.Headers.Add("Cookie", cookies);

        postRequest.Content = new FormUrlEncodedContent(
            new Dictionary<string, string> { ["_token"] = csrfToken, ["dni"] = dni }
        );

        using var postResponse = await httpClient.SendAsync(postRequest, ct);
        if (postResponse.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogDebug(
                "eldni.com devolvió 404 para DNI {Dni}; no hay resultado de fallback.",
                dni
            );
            return null;
        }
        if (!postResponse.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Error al enviar formulario a eldni.com: {postResponse.StatusCode}"
            );

        var resultHtml = await postResponse.Content.ReadAsStringAsync(ct);
        return ExtractNameFromEldniHtml(dni, resultHtml);
    }

    // ── Helpers HTML ──

    private static string ExtractCsrfToken(string html)
    {
        const string marker = "name=\"_token\"";
        var idx = html.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return string.Empty;

        var valueStart = html.IndexOf("value=\"", idx, StringComparison.OrdinalIgnoreCase);
        if (valueStart < 0)
            return string.Empty;

        valueStart += 7;
        var valueEnd = html.IndexOf('"', valueStart);
        return valueEnd < 0 ? string.Empty : html[valueStart..valueEnd];
    }

    private static DniLookupResult? ExtractNameFromEldniHtml(string dni, string html)
    {
        const string tableMarker = "table-striped";
        var tableIdx = html.IndexOf(tableMarker, StringComparison.OrdinalIgnoreCase);
        if (tableIdx < 0)
            return null;

        var tbodyIdx = html.IndexOf("<tbody", tableIdx, StringComparison.OrdinalIgnoreCase);
        if (tbodyIdx < 0)
            return null;

        var trIdx = html.IndexOf("<tr", tbodyIdx, StringComparison.OrdinalIgnoreCase);
        if (trIdx < 0)
            return null;

        var cells = new List<string>();
        var searchFrom = trIdx;
        while (cells.Count < 5)
        {
            var tdStart = html.IndexOf("<td", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (tdStart < 0)
                break;

            var contentStart = html.IndexOf('>', tdStart) + 1;
            var contentEnd = html.IndexOf(
                "</td>",
                contentStart,
                StringComparison.OrdinalIgnoreCase
            );
            if (contentEnd < 0)
                break;

            cells.Add(html[contentStart..contentEnd].Trim());
            searchFrom = contentEnd + 5;
        }

        if (cells.Count < 4)
            return null;

        // Columnas: [DNI, Nombres, ApellidoPaterno, ApellidoMaterno]
        var nombres = cells[1];
        var apellidoPaterno = cells[2];
        var apellidoMaterno = cells[3];

        var fullName = string.Join(
            " ",
            new[] { nombres, apellidoPaterno, apellidoMaterno }.Where(s =>
                !string.IsNullOrWhiteSpace(s)
            )
        );
        if (string.IsNullOrWhiteSpace(fullName))
            return null;

        return new DniLookupResult(
            Dni: dni,
            Names: CapitalizeWords(nombres),
            PaternalSurname: CapitalizeWords(apellidoPaterno),
            MaternalSurname: CapitalizeWords(apellidoMaterno),
            FullName: CapitalizeWords(fullName)
        );
    }

    private static string? ExtractCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return null;

        return string.Join("; ", values.Select(c => c.Split(';')[0]));
    }

    internal static string CapitalizeWords(string text) =>
        string.Join(
            ' ',
            text.ToLower()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => char.ToUpper(w[0]) + w[1..])
        );

    // ── API Peru DTOs (privados) ──

    private sealed class ApiPeruDniResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public ApiPeruDniData? Data { get; set; }
    }

    private sealed class ApiPeruDniData
    {
        [JsonPropertyName("nombre_completo")]
        public string? FullName { get; set; }

        [JsonPropertyName("nombres")]
        public string? Nombres { get; set; }

        [JsonPropertyName("apellido_paterno")]
        public string? ApellidoPaterno { get; set; }

        [JsonPropertyName("apellido_materno")]
        public string? ApellidoMaterno { get; set; }

        [JsonPropertyName("numero")]
        public string? Number { get; set; }
    }
}

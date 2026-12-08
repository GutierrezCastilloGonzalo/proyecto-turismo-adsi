using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Enums;
using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;
using IdentityLookup.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IdentityLookup.Infrastructure.Services;

public class RucLookupService(
    HttpClient httpClient,
    INaturalPersonCacheRepository naturalPersonCacheRepo,
    IUbigeoCatalog ubigeoCatalog,
    IOptions<ApiPeruSettings> settings,
    ILogger<RucLookupService> logger
) : IRucLookupService
{
    private const string SunatBaseUrl = "https://e-consultaruc.sunat.gob.pe";
    private readonly ApiPeruSettings _settings = settings.Value;

    /// <summary>
    /// Obtiene los datos de una empresa por RUC.
    /// Intenta scraping de SUNAT primero, luego API Peru como fallback.
    /// </summary>
    public async Task<SunatContributorCache?> FetchByRucAsync(
        string ruc,
        CancellationToken ct = default
    )
    {
        // 1) Intentar scraping SUNAT
        var sunatUnavailable = false;
        try
        {
            var entity = await ScrapeSunatAsync(ruc, ct);
            if (entity is not null)
            {
                logger.LogInformation("RUC {Ruc} resuelto via scraping SUNAT", ruc);
                return entity;
            }
        }
        catch (Exception ex)
        {
            sunatUnavailable = true;
            logger.LogWarning(
                ex,
                "Scraping SUNAT falló para RUC {Ruc}, intentando API Peru como fallback",
                ruc
            );
        }

        // 2) Fallback: API Peru (no expone "Tipo de Documento", entonces no se pobla
        //    NaturalPersonCache por este camino — sigue siendo responsabilidad del RENIEC lookup).
        var apiPeruUnavailable = false;
        try
        {
            var entity = await FetchFromApiPeruAsync(ruc, ct);
            if (entity is not null)
            {
                var reps = await FetchRepresentativesFromApiPeruAsync(ruc, ct);
                entity.AddRepresentatives(reps);
                logger.LogInformation("RUC {Ruc} resuelto via API Peru", ruc);
                return entity;
            }
        }
        catch (Exception ex)
        {
            apiPeruUnavailable = true;
            logger.LogWarning(ex, "API Peru también falló para RUC {Ruc}", ruc);
        }

        // Si TODAS las fuentes configuradas fallaron por un problema de infraestructura
        // (timeout, red, 5xx) — a diferencia de una respuesta limpia de "no encontrado" —
        // se distingue explícitamente para no devolver el mismo 422 que un RUC inválido.
        if (sunatUnavailable && apiPeruUnavailable)
        {
            throw new ExternalServiceUnavailableException(
                $"No se pudo verificar el RUC {ruc}: SUNAT y API Peru no están disponibles "
                    + "en este momento."
            );
        }

        return null;
    }

    // ── SUNAT Scraping ──

    private async Task<SunatContributorCache?> ScrapeSunatAsync(string ruc, CancellationToken ct)
    {
        using var initRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"{SunatBaseUrl}/cl-ti-itmrconsruc/FrameCriterioBusquedaWeb.jsp"
        );
        initRequest.Headers.Add("Accept", "text/html");
        initRequest.Headers.Add(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
        );

        using var initResponse = await httpClient.SendAsync(initRequest, ct);
        if (!initResponse.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "No se pudo obtener la página inicial de SUNAT para RUC {Ruc}: {Status}",
                ruc,
                initResponse.StatusCode
            );
            return null;
        }

        var cookies = ExtractCookies(initResponse);
        var token = GenerateToken(52);

        var formData = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["accion"] = "consPorRuc",
                ["razSoc"] = "",
                ["nroRuc"] = ruc,
                ["nrodoc"] = "",
                ["token"] = token,
                ["contexto"] = "ti-it",
                ["modo"] = "1",
                ["rbtnTipo"] = "1",
                ["search1"] = ruc,
                ["tipdoc"] = "1",
                ["search2"] = "",
                ["search3"] = "",
                ["codigo"] = "",
            }
        );

        using var postRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias"
        );
        postRequest.Headers.Add("Accept", "text/html");
        postRequest.Headers.Add(
            "Referer",
            $"{SunatBaseUrl}/cl-ti-itmrconsruc/FrameCriterioBusquedaWeb.jsp"
        );
        postRequest.Headers.Add(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
        );
        if (!string.IsNullOrEmpty(cookies))
            postRequest.Headers.Add("Cookie", cookies);
        postRequest.Content = formData;

        using var postResponse = await httpClient.SendAsync(postRequest, ct);
        if (!postResponse.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "No se pudo enviar el formulario a SUNAT para RUC {Ruc}: {Status}",
                ruc,
                postResponse.StatusCode
            );
            return null;
        }

        var html = await postResponse.Content.ReadAsStringAsync(ct);

        if (
            html.Contains("captcha", StringComparison.OrdinalIgnoreCase)
            || html.Contains("código de verificación", StringComparison.OrdinalIgnoreCase)
        )
        {
            logger.LogWarning("SUNAT requiere captcha para RUC {Ruc}", ruc);
            return null;
        }

        var entity = ParseSunatHtml(html, ruc);
        if (entity is null)
            return null;

        var updatedCookies = ExtractCookies(postResponse) ?? cookies;
        var reps = await ScrapeSunatRepresentativesAsync(
            ruc,
            entity.BusinessName ?? "",
            updatedCookies ?? "",
            ct
        );
        entity.AddRepresentatives(reps);

        // Side-effect: si la ficha tiene el campo "Tipo de Documento" (solo RUC 10/15/17 de
        // personas naturales), poblar NaturalPersonCache para que el próximo DNI lookup sea
        // un cache hit sin golpear RENIEC.
        await PopulateNaturalPersonCacheFromHtmlIfApplicable(html, ct);

        return entity;
    }

    private SunatContributorCache? ParseSunatHtml(string html, string ruc)
    {
        string? businessName = null;

        var rucIdx = html.IndexOf(ruc, StringComparison.Ordinal);
        if (rucIdx >= 0)
        {
            var dashIdx = html.IndexOf('-', rucIdx);
            if (dashIdx >= 0)
            {
                var endIdx = html.IndexOf('<', dashIdx);
                if (endIdx >= 0)
                    businessName = html[(dashIdx + 1)..endIdx].Trim();
            }
        }

        if (!EsRazonSocialPlausible(businessName))
        {
            logger.LogWarning(
                "No se pudo extraer el nombre del contribuyente para RUC {Ruc}. Extraido: {Extraido}",
                ruc,
                businessName
            );
            return null;
        }

        // Campos simples — cada ExtractFieldValue prueba ambos formatos (label y valor from divs) y limpia HTML.
        var status = ExtractFieldValue(html, "Estado del Contribuyente");
        var condition =
            ExtractFieldValue(html, "Condici&oacute;n del Contribuyente")
            ?? ExtractFieldValue(html, "Condición del Contribuyente");
        var address = ExtractFieldValue(html, "Domicilio Fiscal");

        var tradeName = ExtractFieldValue(html, "Nombre Comercial");

        var contributorTypeRaw = ExtractFieldValue(html, "Tipo Contribuyente");

        var registrationDate = ParseSunatDate(
            ExtractFieldValue(html, "Fecha de Inscripci&oacute;n")
                ?? ExtractFieldValue(html, "Fecha de Inscripción")
        );
        var activityStartDate = ParseSunatDate(
            ExtractFieldValue(html, "Fecha de Inicio de Actividades")
        );

        var cpeEmissionRaw =
            ExtractFieldValue(html, "Sistema Emisi&oacute;n de Comprobante")
            ?? ExtractFieldValue(html, "Sistema Emisión de Comprobante");
        var accountingRaw = ExtractFieldValue(html, "Sistema Contabilidad");

        var electronicEmitterSince = ParseSunatDate(
            ExtractFieldValue(html, "Emisor electr&oacute;nico desde")
                ?? ExtractFieldValue(html, "Emisor electrónico desde")
        );
        var pleAffiliatedSinceRaw = ExtractFieldValue(html, "Afiliado al PLE desde");
        var pleAffiliatedSince = ParseSunatDate(pleAffiliatedSinceRaw);
        var electronicReceiptsRaw =
            ExtractFieldValue(html, "Comprobantes Electr&oacute;nicos")
            ?? ExtractFieldValue(html, "Comprobantes Electrónicos");

        // Campos de tabla (lista de strings).
        var economicActivitiesRaw =
            ExtractTableRows(html, "Actividad(es) Econ&oacute;mica(s)")
            ?? ExtractTableRows(html, "Actividad(es) Económica(s)")
            ?? [];
        var economicActivities = economicActivitiesRaw
            .Select(ParseEconomicActivity)
            .Where(a => a is not null)
            .Select(a => a!)
            .ToList();

        var authorizedPrintedReceipts = ExtractTableRows(html, "Comprobantes de Pago") ?? [];

        var electronicEmissionRaw =
            ExtractTableRows(html, "Sistema de Emisi&oacute;n Electr&oacute;nica")
            ?? ExtractTableRows(html, "Sistema de Emisión Electrónica")
            ?? [];
        var electronicEmissionSystems = electronicEmissionRaw
            .Select(ParseElectronicEmissionInfo)
            .ToList();

        var padronesRaw = ExtractTableRows(html, "Padrones") ?? [];
        var sunatPadrones =
            padronesRaw.Count == 1
            && padronesRaw[0].Equals("NINGUNO", StringComparison.OrdinalIgnoreCase)
                ? []
                : padronesRaw;

        // Parsear el domicilio fiscal para extraer ubigeo (formato SUNAT: "...DEPTO - PROV - DIST").
        // Si no matchea el formato, ParseFiscalAddress devuelve el address completo + match vacío.
        var addressParse = ubigeoCatalog.ParseFiscalAddress(address);
        var addressLine = addressParse.AddressLine ?? address;

        return new SunatContributorCache(
            ruc: ruc,
            businessName: businessName,
            tradeName: tradeName,
            contributorType: ParseContributorType(contributorTypeRaw),
            registrationDate: registrationDate,
            activityStartDate: activityStartDate,
            status: ParseContributorStatus(status),
            condition: ParseContributorCondition(condition),
            address: addressLine,
            fullAddress: address,
            department: addressParse.Match.Department?.Name ?? ExtractDepartment(address ?? ""),
            province: addressParse.Match.Province?.Name,
            district: addressParse.Match.District?.Name,
            ubigeoSunat: addressParse.Match.UbigeoCode,
            cpeEmissionSystem: ParseCpeEmissionSystem(cpeEmissionRaw),
            accountingSystem: ParseAccountingSystem(accountingRaw),
            economicActivities: economicActivities,
            authorizedPrintedReceipts: authorizedPrintedReceipts,
            electronicEmissionSystems: electronicEmissionSystems,
            electronicEmitterSince: electronicEmitterSince,
            electronicReceipts: ParseElectronicReceiptsList(electronicReceiptsRaw),
            pleAffiliatedSince: pleAffiliatedSince,
            sunatPadrones: sunatPadrones
        );
    }

    /// <summary>
    /// Side-effect inline del scraping: si la ficha tiene el campo "Tipo de Documento"
    /// (exclusivo de RUC 10/15/17), lo parsea y agrega un <c>NaturalPersonCache</c> al repo
    /// si aún no existe para ese DNI. El save lo hace el caller.
    ///
    /// Formato SUNAT: <c>"DNI  12345678 - APELLIDO_PATERNO APELLIDO_MATERNO, NOMBRES"</c>
    /// Regex: <c>^(\w+)\s+(\S+)\s*-\s*(.+)$</c> (whitespace inconsistente entre tipo y número).
    /// </summary>
    private async Task PopulateNaturalPersonCacheFromHtmlIfApplicable(
        string html,
        CancellationToken ct
    )
    {
        var raw = ExtractFieldValue(html, "Tipo de Documento");
        if (string.IsNullOrWhiteSpace(raw))
            return;

        var match = Regex.Match(raw.Trim(), @"^(\w+)\s+(\S+)\s*-\s*(.+)$");
        if (!match.Success)
            return;

        var docNumber = match.Groups[2].Value.Trim();
        var fullNamePart = match.Groups[3].Value.Trim();

        // "APELLIDO_PATERNO APELLIDO_MATERNO, NOMBRES"
        var commaIdx = fullNamePart.IndexOf(',');
        var surnames = commaIdx >= 0 ? fullNamePart[..commaIdx].Trim() : fullNamePart;
        var firstNames = commaIdx >= 0 ? fullNamePart[(commaIdx + 1)..].Trim() : string.Empty;

        var surnameParts = surnames.Split(
            ' ',
            2,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
        var paternal = surnameParts.Length > 0 ? surnameParts[0] : string.Empty;
        var maternal = surnameParts.Length > 1 ? surnameParts[1] : string.Empty;

        var fullName = string.IsNullOrWhiteSpace(maternal)
            ? $"{firstNames} {paternal}".Trim()
            : $"{firstNames} {paternal} {maternal}".Trim();

        // Idempotente: si ya hay cache RENIEC para este DNI, no se duplica.
        var existing = await naturalPersonCacheRepo.FindByDniAsync(docNumber, ct);
        if (existing is not null)
            return;

        naturalPersonCacheRepo.Add(
            new NaturalPersonCache(
                dni: docNumber,
                names: firstNames,
                paternalSurname: paternal,
                maternalSurname: maternal,
                name: fullName
            )
        );
    }

    private async Task<List<LegalRepresentativeCache>> ScrapeSunatRepresentativesAsync(
        string ruc,
        string businessName,
        string cookies,
        CancellationToken ct
    )
    {
        try
        {
            // Pausa para simular comportamiento humano y evitar bloqueos
            await Task.Delay(1500, ct);

            var formData = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["accion"] = "getRepLeg",
                    ["contexto"] = "ti-it",
                    ["modo"] = "1",
                    ["desRuc"] = businessName,
                    ["nroRuc"] = ruc,
                }
            );

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias"
            );
            request.Headers.Add("Accept", "text/html");
            request.Headers.Add("Referer", $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias");
            request.Headers.Add(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                    + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
            );
            if (!string.IsNullOrEmpty(cookies))
                request.Headers.Add("Cookie", cookies);
            request.Content = formData;

            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return [];

            var html = await response.Content.ReadAsStringAsync(ct);

            if (
                html.Contains("Request Rejected", StringComparison.OrdinalIgnoreCase)
                || html.Contains("rejected", StringComparison.OrdinalIgnoreCase)
            )
                return [];

            return ParseRepresentativesHtml(html);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falló scraping de representantes para RUC {Ruc}", ruc);
            return [];
        }
    }

    // ── Scraping SUNAT: Establecimientos Anexos ──

    /// <summary>
    /// Scrape de establecimientos anexos via POST <c>accion=getLocAnex</c>.
    /// Misma mecánica que <see cref="ScrapeSunatRepresentativesAsync"/> — reutiliza cookies de sesión.
    /// </summary>
    private async Task<List<EstablishmentLookupResult>> ScrapeSunatEstablishmentsAsync(
        string ruc,
        string businessName,
        string cookies,
        CancellationToken ct
    )
    {
        try
        {
            await Task.Delay(1500, ct);

            var formData = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["accion"] = "getLocAnex",
                    ["contexto"] = "ti-it",
                    ["modo"] = "1",
                    ["desRuc"] = businessName,
                    ["nroRuc"] = ruc,
                }
            );

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias"
            );
            request.Headers.Add("Accept", "text/html");
            request.Headers.Add("Referer", $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias");
            request.Headers.Add(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                    + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
            );
            if (!string.IsNullOrEmpty(cookies))
                request.Headers.Add("Cookie", cookies);
            request.Content = formData;

            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return [];

            var html = await response.Content.ReadAsStringAsync(ct);

            if (
                html.Contains("Request Rejected", StringComparison.OrdinalIgnoreCase)
                || html.Contains("rejected", StringComparison.OrdinalIgnoreCase)
            )
                return [];

            return ParseEstablishmentsHtml(html);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falló scraping de establecimientos para RUC {Ruc}", ruc);
            return [];
        }
    }

    /// <summary>
    /// Parsea el HTML de la tabla de establecimientos anexos (respuesta de <c>getLocAnex</c>).
    /// Columnas: Código | Tipo de Establecimiento | Dirección | Actividad Económica.
    /// La dirección viene con bloques de espacios enormes — se normaliza con regex.
    /// </summary>
    private List<EstablishmentLookupResult> ParseEstablishmentsHtml(string html)
    {
        var result = new List<EstablishmentLookupResult>();
        var searchFrom = 0;

        while (true)
        {
            var trStart = html.IndexOf("<tr", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (trStart < 0)
                break;

            var trEnd = html.IndexOf("</tr>", trStart, StringComparison.OrdinalIgnoreCase);
            if (trEnd < 0)
                break;

            var row = html[trStart..trEnd];
            var cells = ExtractTableCells(row);

            // Skip header row and rows without enough cells
            if (
                cells.Count >= 3
                && !cells[0].Contains("Código", StringComparison.OrdinalIgnoreCase)
                && !cells[0].Contains("Codigo", StringComparison.OrdinalIgnoreCase)
                && cells[0].Length == 4
                && cells[0].All(char.IsDigit)
            )
            {
                var code = cells[0].Trim();
                var typeRaw = NormalizeSpaces(cells.Count > 1 ? cells[1] : null);
                var fullAddress = NormalizeSpaces(cells.Count > 2 ? cells[2] : null);
                var activity = cells.Count > 3 ? NormalizeSpaces(cells[3]) : null;
                if (activity == "-")
                    activity = null;

                // Parsear dirección → ubigeo via IUbigeoCatalog
                var addressParse = ubigeoCatalog.ParseFiscalAddress(fullAddress);

                result.Add(
                    new EstablishmentLookupResult(
                        SunatCode: code,
                        EstablishmentTypeRaw: typeRaw,
                        EconomicActivity: activity,
                        Address: addressParse.AddressLine ?? fullAddress,
                        FullAddress: fullAddress,
                        Department: addressParse.Match.Department?.Name,
                        Province: addressParse.Match.Province?.Name,
                        District: addressParse.Match.District?.Name,
                        UbigeoSunat: addressParse.Match.UbigeoCode,
                        UbigeoAccumulated: null
                    )
                );
            }

            searchFrom = trEnd + 5;
        }

        return result;
    }

    private static string? NormalizeSpaces(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return Regex.Replace(value.Trim(), @"\s{2,}", " ");
    }

    private static List<LegalRepresentativeCache> ParseRepresentativesHtml(string html)
    {
        var result = new List<LegalRepresentativeCache>();
        var searchFrom = 0;

        while (true)
        {
            var trStart = html.IndexOf("<tr", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (trStart < 0)
                break;

            var trEnd = html.IndexOf("</tr>", trStart, StringComparison.OrdinalIgnoreCase);
            if (trEnd < 0)
                break;

            var row = html[trStart..trEnd];
            var cells = ExtractTableCells(row);

            if (
                cells.Count >= 3
                && !cells[0].Contains("Documento", StringComparison.OrdinalIgnoreCase)
                && !cells[0].Contains("Tipo", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(cells[2])
                && cells[2].Length > 3
            )
            {
                result.Add(
                    new LegalRepresentativeCache(
                        documentType: cells.Count > 0 ? cells[0] : "DNI",
                        documentNumber: cells.Count > 1 ? cells[1] : null,
                        name: cells.Count > 2 ? cells[2] : null,
                        position: cells.Count > 3 ? cells[3] : "REPRESENTANTE LEGAL",
                        dateFrom: cells.Count > 4 ? cells[4] : null,
                        sunatContributorCacheId: Guid.Empty
                    )
                );
            }

            searchFrom = trEnd + 5;
        }

        return result;
    }

    // ── Lookup combinado: Scraping + API Peru fallback ──

    public async Task<List<EstablishmentLookupResult>> FetchAllEstablishmentsAsync(
        string ruc,
        CancellationToken ct = default
    )
    {
        var results = new List<EstablishmentLookupResult>();

        // ── 1. Intentar scraping SUNAT ──
        try
        {
            // 1a. Abrir sesión + obtener ficha principal
            using var initRequest = new HttpRequestMessage(
                HttpMethod.Get,
                $"{SunatBaseUrl}/cl-ti-itmrconsruc/FrameCriterioBusquedaWeb.jsp"
            );
            initRequest.Headers.Add("Accept", "text/html");
            initRequest.Headers.Add(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                    + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
            );

            using var initResponse = await httpClient.SendAsync(initRequest, ct);
            if (initResponse.IsSuccessStatusCode)
            {
                var cookies = ExtractCookies(initResponse);
                var token = GenerateToken(52);

                var formData = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["accion"] = "consPorRuc",
                        ["razSoc"] = "",
                        ["nroRuc"] = ruc,
                        ["nrodoc"] = "",
                        ["token"] = token,
                        ["contexto"] = "ti-it",
                        ["modo"] = "1",
                        ["rbtnTipo"] = "1",
                        ["search1"] = ruc,
                        ["tipdoc"] = "1",
                        ["search2"] = "",
                        ["search3"] = "",
                        ["codigo"] = "",
                    }
                );

                using var postRequest = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{SunatBaseUrl}/cl-ti-itmrconsruc/jcrS00Alias"
                );
                postRequest.Headers.Add("Accept", "text/html");
                postRequest.Headers.Add(
                    "Referer",
                    $"{SunatBaseUrl}/cl-ti-itmrconsruc/FrameCriterioBusquedaWeb.jsp"
                );
                postRequest.Headers.Add(
                    "User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
                        + "(KHTML, like Gecko) Chrome/133.0.0.0 Safari/537.36"
                );
                if (!string.IsNullOrEmpty(cookies))
                    postRequest.Headers.Add("Cookie", cookies);
                postRequest.Content = formData;

                using var postResponse = await httpClient.SendAsync(postRequest, ct);
                if (postResponse.IsSuccessStatusCode)
                {
                    var html = await postResponse.Content.ReadAsStringAsync(ct);

                    if (
                        !html.Contains("captcha", StringComparison.OrdinalIgnoreCase)
                        && !html.Contains(
                            "código de verificación",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        // 1b. Extraer domicilio fiscal de la ficha principal
                        var fiscalAddress = ExtractFieldValue(html, "Domicilio Fiscal");
                        if (!string.IsNullOrWhiteSpace(fiscalAddress) && fiscalAddress != "-")
                        {
                            var addressParse = ubigeoCatalog.ParseFiscalAddress(fiscalAddress);
                            results.Add(
                                new EstablishmentLookupResult(
                                    SunatCode: "0000",
                                    EstablishmentTypeRaw: "DOMICILIO FISCAL",
                                    EconomicActivity: null,
                                    Address: addressParse.AddressLine ?? fiscalAddress,
                                    FullAddress: NormalizeSpaces(fiscalAddress),
                                    Department: addressParse.Match.Department?.Name,
                                    Province: addressParse.Match.Province?.Name,
                                    District: addressParse.Match.District?.Name,
                                    UbigeoSunat: addressParse.Match.UbigeoCode,
                                    UbigeoAccumulated: null
                                )
                            );
                        }

                        // 1c. Extraer business name para el POST de getLocAnex
                        var businessName = ExtractBusinessNameFromHtml(html, ruc);
                        var updatedCookies = ExtractCookies(postResponse) ?? cookies;

                        // 1d. Scrape establecimientos anexos
                        if (!string.IsNullOrWhiteSpace(businessName))
                        {
                            var annexes = await ScrapeSunatEstablishmentsAsync(
                                ruc,
                                businessName,
                                updatedCookies ?? "",
                                ct
                            );
                            results.AddRange(annexes);
                        }

                        if (results.Count > 0)
                        {
                            logger.LogInformation(
                                "Establecimientos de RUC {Ruc} resueltos via scraping SUNAT ({Count} total)",
                                ruc,
                                results.Count
                            );
                            return results;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Scraping SUNAT de establecimientos falló para RUC {Ruc}, intentando API Peru",
                ruc
            );
        }

        // ── 2. Fallback: API Peru ──
        try
        {
            // 2a. Domicilio fiscal
            var domicile = await FetchFiscalDomicileAsync(ruc, ct);
            if (domicile is not null)
                results.Add(domicile);

            // 2b. Establecimientos anexos
            var annexes = await FetchEstablishmentsAsync(ruc, ct);
            results.AddRange(annexes);

            if (results.Count > 0)
            {
                logger.LogInformation(
                    "Establecimientos de RUC {Ruc} resueltos via API Peru ({Count} total)",
                    ruc,
                    results.Count
                );
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "API Peru de establecimientos también falló para RUC {Ruc}", ruc);
        }

        return results;
    }

    /// <summary>
    /// Extrae el nombre del contribuyente desde el HTML de la ficha principal.
    /// Necesario para el POST de <c>getLocAnex</c> (parámetro <c>desRuc</c>).
    /// </summary>
    private static string? ExtractBusinessNameFromHtml(string html, string ruc)
    {
        var rucIdx = html.IndexOf(ruc, StringComparison.Ordinal);
        if (rucIdx < 0)
            return null;

        var dashIdx = html.IndexOf('-', rucIdx);
        if (dashIdx < 0)
            return null;

        var endIdx = html.IndexOf('<', dashIdx);
        if (endIdx < 0)
            return null;

        return html[(dashIdx + 1)..endIdx].Trim();
    }

    // ── API Peru Fallback ──

    private async Task<SunatContributorCache?> FetchFromApiPeruAsync(
        string ruc,
        CancellationToken ct
    )
    {
        if (string.IsNullOrWhiteSpace(_settings.Token))
        {
            logger.LogWarning("Token de API Peru no configurado");
            return null;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            _settings.BuildEndpoint("ruc_sunat")
        );
        request.Headers.Add("Accept", "application/json");
        request.Headers.Add("Authorization", $"Bearer {_settings.Token}");
        request.Content = JsonContent.Create(new { ruc });

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("API Peru ruc_sunat retornó {Status}", response.StatusCode);
            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<ApiPeruRucResponse>(ct);
        var data = result?.Data;
        if (data is null)
            return null;

        return new SunatContributorCache(
            ruc: ruc,
            businessName: data.BusinessName,
            address: data.Address,
            fullAddress: data.FullAddress,
            status: ParseContributorStatus(data.Status),
            condition: ParseContributorCondition(data.Condition),
            department: data.Department,
            province: data.Province,
            district: data.District,
            ubigeoSunat: data.UbigeoSunat,
            isWithholdingAgent: data.IsWithholdingAgent,
            isPerceptionAgent: data.IsPerceptionAgent,
            isFuelPerceptionAgent: data.IsFuelPerceptionAgent,
            isGoodTaxpayer: data.IsGoodTaxpayer
        );
    }

    /// <summary>
    /// Si lo extraído puede ser una razón social, o es un pedazo del markup de la página.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>El corte no sabe cuándo falló.</b> <see cref="ParseSunatHtml"/> arma el nombre tomando el
    /// HTML entre el RUC, el siguiente <c>-</c> y el siguiente <c>&lt;</c>. Cuando la ficha SÍ trae
    /// al contribuyente eso da la razón social; cuando NO —RUC inexistente— el mismo corte agarra
    /// lo que haya, y devolvía un registro con un fragmento de markup como razón social.
    /// </para>
    /// <para>
    /// Eso no se quedaba en la respuesta: se <b>cacheaba</b>. Medido contra la API el 2026-08-27,
    /// el RUC <c>20999999999</c> respondía <c>200</c> con
    /// <c>businessName = "footer text-center\"&gt;"</c> y una fila nueva en
    /// <c>SunatContributorCache</c>. Y como el registro sintético no es nulo, el fallback a
    /// ApiPeru en <c>FetchByRucAsync</c> <b>ni se intentaba</b>: la basura ganaba antes.
    /// </para>
    /// <para>
    /// Por el corte, la basura <b>nunca contiene <c>&lt;</c></b> pero sí arrastra un <c>&gt;</c> o
    /// un <c>atributo="</c> del markup que quedó a la izquierda. La comilla sola <b>no</b> alcanza
    /// para condenar: hay razones sociales legítimas con ellas (<c>ASOCIACION "SAN JOSE"</c>). Lo
    /// que ninguna lleva nunca es un ángulo.
    /// </para>
    /// </remarks>
    public static bool EsRazonSocialPlausible(string? extraido)
    {
        if (string.IsNullOrWhiteSpace(extraido))
            return false;

        if (extraido.Contains('<') || extraido.Contains('>'))
            return false;

        // `atributo="` o `atributo = "` — una asignación de atributo HTML que sobrevivió al corte.
        return !extraido.Replace(" ", string.Empty).Contains("=\"", StringComparison.Ordinal);
    }

    // ── Parsers SUNAT → Enum ──

    private static ContributorStatus? ParseContributorStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var n = raw.Trim().ToUpperInvariant();
        return n switch
        {
            "ACTIVO" => ContributorStatus.Active,
            "SUSPENSION TEMPORAL" or "SUSPENSIÓN TEMPORAL" => ContributorStatus.TemporarySuspension,
            "BAJA DE OFICIO" => ContributorStatus.TerminationByOffice,
            "BAJA PROVISIONAL" => ContributorStatus.ProvisionalTermination,
            "BAJA DEFINITIVA" => ContributorStatus.DefinitiveTermination,
            _ => null,
        };
    }

    private static ContributorCondition? ParseContributorCondition(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var n = raw.Trim().ToUpperInvariant();
        return n switch
        {
            "HABIDO" => ContributorCondition.Found,
            "NO HALLADO" => ContributorCondition.NotLocated,
            "NO HABIDO" => ContributorCondition.NotFound,
            "PENDIENTE" => ContributorCondition.Pending,
            _ => null,
        };
    }

    public async Task<List<EstablishmentLookupResult>> FetchEstablishmentsAsync(
        string ruc,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(_settings.Token))
        {
            logger.LogWarning(
                "Token de API Peru no configurado; saltando fetch de establecimientos"
            );
            return [];
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _settings.BuildEndpoint("ruc-establecimientos-anexos")
            );
            request.Headers.Add("Accept", "application/json");
            request.Headers.Add("Authorization", $"Bearer {_settings.Token}");
            request.Content = JsonContent.Create(new { ruc });

            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var text = await response.Content.ReadAsStringAsync(ct);
                if (
                    text.Contains("plan actual no tiene acceso", StringComparison.OrdinalIgnoreCase)
                )
                {
                    logger.LogWarning(
                        "API Peru ruc_establecimientos: el plan actual no tiene acceso"
                    );
                    return [];
                }
                logger.LogWarning(
                    "API Peru ruc_establecimientos retornó {Status}",
                    response.StatusCode
                );
                return [];
            }

            var result = await response.Content.ReadFromJsonAsync<ApiPeruEstablishmentsResponse>(
                ct
            );
            if (result?.Data is not { } establishments)
                return [];

            return establishments
                .Select(e => new EstablishmentLookupResult(
                    SunatCode: e.Code ?? "",
                    EstablishmentTypeRaw: e.EstablishmentType,
                    EconomicActivity: e.EconomicActivity,
                    Address: e.Address,
                    FullAddress: e.FullAddress,
                    Department: e.Department,
                    Province: e.Province,
                    District: e.District,
                    // Preferir el último elemento del array acumulado (2, 4 o 6 dígitos
                    // según el nivel más específico que SUNAT reporta). Fallback a ubigeo_sunat.
                    UbigeoSunat: e.Ubigeo?.LastOrDefault(s => !string.IsNullOrWhiteSpace(s))
                        ?? e.UbigeoSunat,
                    UbigeoAccumulated: e.Ubigeo
                ))
                .Where(e => !string.IsNullOrWhiteSpace(e.SunatCode))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falló obtener establecimientos de API Peru para RUC {Ruc}", ruc);
            return [];
        }
    }

    public async Task<EstablishmentLookupResult?> FetchFiscalDomicileAsync(
        string ruc,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(_settings.Token))
        {
            logger.LogWarning(
                "Token de API Peru no configurado; saltando fetch de domicilio fiscal"
            );
            return null;
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _settings.BuildEndpoint("ruc-domicilio-fiscal")
            );
            request.Headers.Add("Accept", "application/json");
            request.Headers.Add("Authorization", $"Bearer {_settings.Token}");
            request.Content = JsonContent.Create(new { ruc });

            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "API Peru ruc-domicilio-fiscal retornó {Status} para RUC {Ruc}",
                    response.StatusCode,
                    ruc
                );
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<ApiPeruFiscalDomicileResponse>(
                ct
            );
            if (result is not { Success: true, Data: { } data })
                return null;

            return new EstablishmentLookupResult(
                SunatCode: data.Code ?? "0000",
                EstablishmentTypeRaw: data.EstablishmentType,
                EconomicActivity: data.EconomicActivity,
                Address: data.Address,
                FullAddress: data.FullAddress,
                Department: data.Department,
                Province: data.Province,
                District: data.District,
                UbigeoSunat: data.Ubigeo?.LastOrDefault(s => !string.IsNullOrWhiteSpace(s))
                    ?? data.UbigeoSunat,
                UbigeoAccumulated: data.Ubigeo
            );
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falló obtener domicilio fiscal de API Peru para RUC {Ruc}", ruc);
            return null;
        }
    }

    private async Task<List<LegalRepresentativeCache>> FetchRepresentativesFromApiPeruAsync(
        string ruc,
        CancellationToken ct
    )
    {
        if (string.IsNullOrWhiteSpace(_settings.Token))
            return [];

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _settings.BuildEndpoint("ruc_representantes")
            );
            request.Headers.Add("Accept", "application/json");
            request.Headers.Add("Authorization", $"Bearer {_settings.Token}");
            request.Content = JsonContent.Create(new { ruc });

            using var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var text = await response.Content.ReadAsStringAsync(ct);
                if (
                    text.Contains("plan actual no tiene acceso", StringComparison.OrdinalIgnoreCase)
                )
                {
                    logger.LogWarning(
                        "API Peru ruc_representantes: el plan actual no tiene acceso"
                    );
                    return [];
                }
                logger.LogWarning(
                    "API Peru ruc_representantes retornó {Status}",
                    response.StatusCode
                );
                return [];
            }

            var result = await response.Content.ReadFromJsonAsync<ApiPeruRepresentativesResponse>(
                ct
            );
            if (result?.Data is not { } reps)
                return [];

            return reps.Select(r => new LegalRepresentativeCache(
                    documentType: r.DocumentType,
                    documentNumber: r.DocumentNumber,
                    name: r.Name,
                    position: r.Position,
                    dateFrom: r.DateFrom,
                    sunatContributorCacheId: Guid.Empty
                ))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falló obtener representantes de API Peru para RUC {Ruc}", ruc);
            return [];
        }
    }

    // ── Helpers ──

    private static string? ExtractCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return null;

        return string.Join("; ", values.Select(c => c.Split(';')[0]));
    }

    private static string GenerateToken(int length)
    {
        const string chars = "0123456789abcdefghijklmnopqrstuvwxyz";
        return string.Create(
            length,
            chars,
            (span, c) =>
            {
                for (var i = 0; i < span.Length; i++)
                    span[i] = c[Random.Shared.Next(c.Length)];
            }
        );
    }

    private static string? ExtractLabeledValue(string html, string label)
    {
        var idx = html.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
            return null;

        var afterLabel = html.Substring(idx + label.Length);

        var valueStartMatch = System.Text.RegularExpressions.Regex.Match(
            afterLabel,
            @"(?:<\/h4>\s*|<\/strong>\s*|<\/td>\s*<td.*?>|:\s*)(?:<br\/?>)?(?:[\r\n\t]+)?\s*([^<]+)"
        );

        if (valueStartMatch.Success && valueStartMatch.Groups.Count > 1)
        {
            var value = valueStartMatch.Groups[1].Value.Trim().Replace("\r", "").Replace("\n", " ");
            value = System.Text.RegularExpressions.Regex.Replace(value, @"\s+", " ");

            return string.IsNullOrWhiteSpace(value) || value == "-" ? null : value;
        }

        return null;
    }

    private static string? ExtractValueFromDivs(string html, string label)
    {
        // El HTML viejo y sucio de la SUNAT suele tener:
        // <h4 class="list-group-item-heading">Domicilio Fiscal:</h4>
        // </div>
        // <div class="col-sm-7">
        // <p class="list-group-item-text">CAL.PAZ SOLDAN...</p>

        // Expresión regular ajustada para permitir cierres o aperturas de <div>
        var match = System.Text.RegularExpressions.Regex.Match(
            html,
            $@"<h4[^>]*>{label}[^<]*<\/h4>(?:\s*<\/div>\s*<div[^>]*>)?\s*<p[^>]*>(.*?)<\/p>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
                | System.Text.RegularExpressions.RegexOptions.Singleline
        );

        if (!match.Success)
        {
            match = System.Text.RegularExpressions.Regex.Match(
                html,
                $@"{label}.*?<\/td>\s*<td[^>]*>(.*?)<\/td>",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    | System.Text.RegularExpressions.RegexOptions.Singleline
            );
        }

        if (match.Success && match.Groups.Count > 1)
        {
            var value = match.Groups[1].Value.Trim();
            value = System
                .Text.RegularExpressions.Regex.Replace(value, "<.*?>", String.Empty)
                .Trim();
            value = System.Text.RegularExpressions.Regex.Replace(value, @"\s+", " ");
            return string.IsNullOrWhiteSpace(value) || value == "-" ? null : value;
        }

        return null;
    }

    /// <summary>
    /// Extrae un valor simple (campo tipo <h4>Label:</h4>...<p>VALUE</p>).
    /// Prueba ambos formatos (labeled y from-divs), limpia HTML, colapsa whitespace.
    /// Retorna null si no encuentra el campo o si el valor es "-" (SUNAT usa "-" para campos vacíos).
    /// </summary>
    private static string? ExtractFieldValue(string html, string label)
    {
        var result = ExtractLabeledValue(html, label) ?? ExtractValueFromDivs(html, label);
        if (string.IsNullOrWhiteSpace(result))
            return null;
        result = Regex.Replace(result, "<.*?>", string.Empty);
        result = Regex.Replace(result, @"\s{2,}", " ").Trim();
        if (string.IsNullOrWhiteSpace(result) || result == "-")
            return null;
        return result;
    }

    /// <summary>
    /// Extrae las filas de una <table class="tblResultado"> bajo un <h4>Label:</h4>.
    /// Cada fila se toma del primer <td> del <tr>. Los comentarios HTML entre filas se ignoran.
    /// Retorna lista vacía si no hay tabla.
    /// </summary>
    private static List<string> ExtractTableRows(string html, string label)
    {
        var labelIdx = html.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (labelIdx < 0)
            return [];

        var tableStart = html.IndexOf("tblResultado", labelIdx, StringComparison.Ordinal);
        if (tableStart < 0)
            return [];
        // No debe haber OTRO <h4> entre el label y la tabla (evita matchear la tabla del siguiente campo).
        var nextLabelIdx = html.IndexOf(
            "list-group-item-heading",
            labelIdx + label.Length,
            StringComparison.Ordinal
        );
        if (nextLabelIdx >= 0 && tableStart > nextLabelIdx)
            return [];

        var tableEnd = html.IndexOf("</table>", tableStart, StringComparison.Ordinal);
        if (tableEnd < 0)
            return [];

        var tableHtml = html[tableStart..tableEnd];

        var rows = new List<string>();
        var tdMatches = Regex.Matches(tableHtml, @"<td[^>]*>(.+?)</td>", RegexOptions.Singleline);
        foreach (Match m in tdMatches)
        {
            var cell = m.Groups[1].Value;
            cell = Regex.Replace(cell, "<.*?>", string.Empty);
            cell = Regex.Replace(cell, @"\s{2,}", " ").Trim();
            if (!string.IsNullOrWhiteSpace(cell))
                rows.Add(cell);
        }
        return rows;
    }

    /// <summary>Fecha SUNAT en formato "dd/MM/yyyy". "-" o vacío → null.</summary>
    private static DateOnly? ParseSunatDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
            return null;
        return DateOnly.TryParseExact(raw.Trim(), "dd/MM/yyyy", out var d) ? d : null;
    }

    /// <summary>
    /// Parsea una actividad económica del formato "Principal - 4711 - DESCRIPCIÓN"
    /// o "Secundaria N - 4719 - DESCRIPCIÓN".
    /// </summary>
    private static EconomicActivity? ParseEconomicActivity(string raw)
    {
        var match = Regex.Match(
            raw,
            @"^(Principal|Secundaria\s*\d+)\s*-\s*(\d{4})\s*-\s*(.+)$",
            RegexOptions.IgnoreCase
        );
        if (!match.Success)
            return null;
        var isPrimary = match
            .Groups[1]
            .Value.Trim()
            .StartsWith("Principal", StringComparison.OrdinalIgnoreCase);
        return new EconomicActivity(match.Groups[2].Value, match.Groups[3].Value.Trim(), isPrimary);
    }

    /// <summary>
    /// Parsea un sistema de emisión electrónica. Formatos:
    ///   "FACTURA PORTAL DESDE 06/11/2025"
    ///   "RECIBOS POR HONORARIOS AFILIADO DESDE 02/08/2017"
    ///   "DESDE LOS SISTEMAS DEL CONTRIBUYENTE. AUTORIZ DESDE 01/01/2013"
    /// </summary>
    private static ElectronicEmissionInfo ParseElectronicEmissionInfo(string raw)
    {
        var match = Regex.Match(
            raw,
            @"^(.+?)\s+DESDE\s+(\d{2}/\d{2}/\d{4})$",
            RegexOptions.IgnoreCase
        );
        if (match.Success)
        {
            var desc = Regex
                .Replace(match.Groups[1].Value, @"\s+AFILIADO$", "", RegexOptions.IgnoreCase)
                .Trim();
            return new ElectronicEmissionInfo(desc, ParseSunatDate(match.Groups[2].Value));
        }
        return new ElectronicEmissionInfo(raw.Trim(), null);
    }

    /// <summary>
    /// Parsea la lista CSV: "BOLETA (desde 01/01/2013),FACTURA (desde 06/11/2025),GUIA (desde 25/08/2021)".
    /// </summary>
    private static List<ElectronicReceiptInfo> ParseElectronicReceiptsList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
            return [];
        var result = new List<ElectronicReceiptInfo>();
        var matches = Regex.Matches(
            raw,
            @"(\w[\w\s]+?)\s*\(desde\s+(\d{2}/\d{2}/\d{4})\)",
            RegexOptions.IgnoreCase
        );
        foreach (Match m in matches)
        {
            result.Add(
                new ElectronicReceiptInfo(
                    m.Groups[1].Value.Trim(),
                    ParseSunatDate(m.Groups[2].Value)
                )
            );
        }
        return result;
    }

    private static ContributorType? ParseContributorType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var n = raw.Trim().ToUpperInvariant();
        return n switch
        {
            "PERSONA NATURAL SIN NEGOCIO" => ContributorType.NaturalPersonWithoutBusiness,
            "PERSONA NATURAL CON NEGOCIO" => ContributorType.NaturalPersonWithBusiness,
            "SOCIEDAD CONYUGAL SIN NEGOCIO" => ContributorType.MaritalSocietyWithoutBusiness,
            "SOCIEDAD CONYUGAL CON NEGOCIO" => ContributorType.MaritalSocietyWithBusiness,
            "SUCESION INDIVISA SIN NEGOCIO" or "SUCESIÓN INDIVISA SIN NEGOCIO" =>
                ContributorType.UndividedSuccessionWithoutBusiness,
            "SUCESION INDIVISA CON NEGOCIO" or "SUCESIÓN INDIVISA CON NEGOCIO" =>
                ContributorType.UndividedSuccessionWithBusiness,
            "EMPRESA INDIVIDUAL DE RESP. LTDA"
            or "EMPRESA INDIVIDUAL DE RESPONSABILIDAD LIMITADA" =>
                ContributorType.IndividualLimitedLiabilityCompany,
            "SOCIEDAD CIVIL" => ContributorType.CivilSociety,
            "SOCIEDAD IRREGULAR" => ContributorType.IrregularSociety,
            "ASOCIACION EN PARTICIPACION" or "ASOCIACIÓN EN PARTICIPACIÓN" =>
                ContributorType.ParticipationAssociation,
            "ASOCIACION" or "ASOCIACIÓN" => ContributorType.Association,
            "FUNDACION" or "FUNDACIÓN" => ContributorType.Foundation,
            "SOCIEDAD EN COMANDITA SIMPLE" => ContributorType.SimpleLimitedPartnership,
            "SOCIEDAD COLECTIVA" => ContributorType.CollectiveCompany,
            "INSTITUCION PUBLICA" or "INSTITUCIÓN PÚBLICA" => ContributorType.PublicInstitution,
            "INSTITUCION RELIGIOSA" or "INSTITUCIÓN RELIGIOSA" =>
                ContributorType.ReligiousInstitution,
            "SOCIEDAD DE BENEFICENCIA" => ContributorType.BenefitSociety,
            "ENTIDAD DE AUXILIOS MUTUOS" => ContributorType.MutualAidEntity,
            "UNIVERSIDADES, CENTROS EDUCATIVOS Y CULTURALES" =>
                ContributorType.EducationalOrCulturalCenter,
            "GOBIERNO REGIONAL, LOCAL" or "GOBIERNO REGIONAL O LOCAL" =>
                ContributorType.RegionalOrLocalGovernment,
            "GOBIERNO CENTRAL" => ContributorType.CentralGovernment,
            "COMUNIDAD LABORAL" => ContributorType.LaborCommunity,
            "COMUNIDAD CAMPESINA, NATIVA Y COMUNAL" => ContributorType.PeasantOrNativeCommunity,
            "COOPERATIVAS, SAIS, CAPS" or "COOPERATIVA, SOCIEDAD AGRICOLA" =>
                ContributorType.CooperativeOrAgriculturalSociety,
            "EMPRESA DE PROPIEDAD SOCIAL" => ContributorType.SocialPropertyCompany,
            "SOCIEDAD ANONIMA" or "SOCIEDAD ANÓNIMA" => ContributorType.AnonymousSociety,
            "SOCIEDAD EN COMANDITA POR ACCIONES" => ContributorType.SharePartnershipCommandita,
            "SOCIEDAD COMERCIAL DE RESPONSABILIDAD LIMITADA"
            or "SOCIEDAD COMERCIAL DE RESP. LIMITADA" => ContributorType.LimitedLiabilityCompany,
            "SUCURSAL, AGENCIA O ESTAB. PERMANENTE DE EMPRESA DEL EXTERIOR"
            or "SUCURSAL DE EMPRESA EXTRANJERA" =>
                ContributorType.ForeignBranchPermanentEstablishment,
            "EMPRESA DE DERECHO PUBLICO" or "EMPRESA DE DERECHO PÚBLICO" =>
                ContributorType.PublicLawCompany,
            "EMPRESA ESTATAL DE DERECHO PRIVADO" => ContributorType.StatePrivateLawCompany,
            "EMPRESA DE ECONOMIA MIXTA" or "EMPRESA DE ECONOMÍA MIXTA" =>
                ContributorType.MixedEconomyCompany,
            "ACCIONARIADO DEL ESTADO" => ContributorType.StateShareholding,
            "MISIONES DIPLOMATICAS Y ORGANISMOS INTERNACIONALES" or "MISIÓN DIPLOMÁTICA" =>
                ContributorType.DiplomaticMissionOrInternationalOrg,
            "JUNTA DE PROPIETARIOS" => ContributorType.HomeownersAssociation,
            "OFICINAS DE REPRESENTACION DE NO DOMICILIADOS" =>
                ContributorType.NonDomiciledRepresentationOffice,
            "FONDO MUTUO DE INVERSION" or "FONDO MUTUO DE INVERSIÓN" =>
                ContributorType.MutualInvestmentFund,
            "SOCIEDAD ANONIMA ABIERTA" or "SOCIEDAD ANÓNIMA ABIERTA" =>
                ContributorType.OpenAnonymousSociety,
            "SOCIEDAD ANONIMA CERRADA" or "SOCIEDAD ANÓNIMA CERRADA" =>
                ContributorType.ClosedAnonymousSociety,
            "CONTRATOS DE COLABORACION EMPRESARIAL" =>
                ContributorType.BusinessCollaborationContract,
            "INSTITUCION DE COOPERACION TECNICA" or "INSTITUCIÓN DE COOPERACIÓN TÉCNICA" =>
                ContributorType.TechnicalCooperationInstitution,
            "COMUNIDAD DE BIENES" => ContributorType.CommunityOfGoods,
            "SOCIEDAD MINERA DE RESPONSABILIDAD LIMITADA" =>
                ContributorType.MiningLimitedLiabilityCompany,
            "ASOCIACIONES, FUNDACIONES Y COMITES NO INSCRITOS" =>
                ContributorType.UnregisteredAssociationFoundationCommittee,
            "PARTIDOS POLITICOS, MOVIMIENTOS Y ALIANZAS" or "PARTIDO POLÍTICO" =>
                ContributorType.PoliticalParty,
            "ASOCIACION DE HECHO DE PROFESIONALES" =>
                ContributorType.DeFactoProfessionalAssociation,
            "CAFAE" or "CAFAES" => ContributorType.CafaeAndSubcafae,
            "SINDICATOS, FEDERACIONES" => ContributorType.UnionOrFederation,
            "COLEGIOS PROFESIONALES" => ContributorType.ProfessionalCollege,
            "COMITES INSCRITOS" => ContributorType.RegisteredCommittee,
            "ORGANIZACION SOCIAL DE BASE" => ContributorType.GrassrootsSocialOrganization,
            _ => null,
        };
    }

    private static CpeEmissionSystem? ParseCpeEmissionSystem(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return raw.Trim().ToUpperInvariant() switch
        {
            "MANUAL" => CpeEmissionSystem.Manual,
            "MECANIZADO" => CpeEmissionSystem.Mechanized,
            "COMPUTARIZADO" => CpeEmissionSystem.Computerized,
            _ => null,
        };
    }

    private static AccountingSystem? ParseAccountingSystem(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return raw.Trim().ToUpperInvariant() switch
        {
            "MANUAL" => AccountingSystem.Manual,
            "MECANIZADO" => AccountingSystem.Mechanized,
            "COMPUTARIZADO" => AccountingSystem.Computerized,
            _ => null,
        };
    }

    private static List<string> ExtractTableCells(string row)
    {
        var cells = new List<string>();
        var searchFrom = 0;
        while (true)
        {
            var tdStart = row.IndexOf("<td", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (tdStart < 0)
                break;

            var contentStart = row.IndexOf('>', tdStart) + 1;
            var contentEnd = row.IndexOf("</td>", contentStart, StringComparison.OrdinalIgnoreCase);
            if (contentEnd < 0)
                break;

            cells.Add(row[contentStart..contentEnd].Trim());
            searchFrom = contentEnd + 5;
        }
        return cells;
    }

    private static string? ExtractDepartment(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return null;

        string[] departments =
        [
            "LIMA",
            "AREQUIPA",
            "CUSCO",
            "LA LIBERTAD",
            "PIURA",
            "LAMBAYEQUE",
            "ANCASH",
            "JUNIN",
            "CAJAMARCA",
            "HUANUCO",
            "AYACUCHO",
            "ICA",
            "SAN MARTIN",
            "LORETO",
            "UCAYALI",
            "MADRE DE DIOS",
            "PASCO",
            "MOQUEGUA",
            "TACNA",
            "TUMBES",
            "APURIMAC",
            "HUANCAVELICA",
            "PUNO",
            "CALLAO",
        ];

        var upper = address.ToUpperInvariant();
        return Array.Find(departments, d => upper.Contains(d, StringComparison.Ordinal));
    }

    // ── API Peru DTOs (privados) ──

    private sealed class ApiPeruRucResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public ApiPeruRucData? Data { get; set; }
    }

    private sealed class ApiPeruRucData
    {
        [JsonPropertyName("nombre_o_razon_social")]
        public string? BusinessName { get; set; }

        [JsonPropertyName("direccion")]
        public string? Address { get; set; }

        [JsonPropertyName("direccion_completa")]
        public string? FullAddress { get; set; }

        [JsonPropertyName("estado")]
        public string? Status { get; set; }

        [JsonPropertyName("condicion")]
        public string? Condition { get; set; }

        [JsonPropertyName("departamento")]
        public string? Department { get; set; }

        [JsonPropertyName("provincia")]
        public string? Province { get; set; }

        [JsonPropertyName("distrito")]
        public string? District { get; set; }

        [JsonPropertyName("ubigeo_sunat")]
        public string? UbigeoSunat { get; set; }

        [JsonPropertyName("es_agente_de_retencion")]
        public string? IsWithholdingAgent { get; set; }

        [JsonPropertyName("es_agente_de_percepcion")]
        public string? IsPerceptionAgent { get; set; }

        [JsonPropertyName("es_agente_de_percepcion_combustible")]
        public string? IsFuelPerceptionAgent { get; set; }

        [JsonPropertyName("es_buen_contribuyente")]
        public string? IsGoodTaxpayer { get; set; }
    }

    private sealed class ApiPeruRepresentativesResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public List<ApiPeruRepresentativeData>? Data { get; set; }
    }

    private sealed class ApiPeruRepresentativeData
    {
        [JsonPropertyName("tipo_de_documento")]
        public string? DocumentType { get; set; }

        [JsonPropertyName("numero_de_documento")]
        public string? DocumentNumber { get; set; }

        [JsonPropertyName("nombre")]
        public string? Name { get; set; }

        [JsonPropertyName("cargo")]
        public string? Position { get; set; }

        [JsonPropertyName("fecha_desde")]
        public string? DateFrom { get; set; }
    }

    private sealed class ApiPeruEstablishmentsResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public List<ApiPeruEstablishmentData>? Data { get; set; }
    }

    private sealed class ApiPeruEstablishmentData
    {
        [JsonPropertyName("codigo")]
        public string? Code { get; set; }

        [JsonPropertyName("tipo_de_establecimiento")]
        public string? EstablishmentType { get; set; }

        [JsonPropertyName("actividad_economica")]
        public string? EconomicActivity { get; set; }

        [JsonPropertyName("direccion")]
        public string? Address { get; set; }

        [JsonPropertyName("direccion_completa")]
        public string? FullAddress { get; set; }

        [JsonPropertyName("departamento")]
        public string? Department { get; set; }

        [JsonPropertyName("provincia")]
        public string? Province { get; set; }

        [JsonPropertyName("distrito")]
        public string? District { get; set; }

        [JsonPropertyName("ubigeo_sunat")]
        public string? UbigeoSunat { get; set; }

        /// <summary>
        /// Array acumulado de ubigeo. Ejemplo: ["15", "1501", "150122"] = depto → prov → distrito.
        /// El último elemento es el código más específico disponible (puede ser 2, 4 o 6 dígitos).
        /// Si SUNAT no tiene el nivel más fino, solo vienen los niveles superiores.
        /// </summary>
        [JsonPropertyName("ubigeo")]
        public List<string>? Ubigeo { get; set; }
    }

    /// <summary>
    /// Respuesta de <c>/ruc-domicilio-fiscal</c> — devuelve un objeto (no array)
    /// con la misma estructura que <see cref="ApiPeruEstablishmentData"/>.
    /// </summary>
    private sealed class ApiPeruFiscalDomicileResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public ApiPeruEstablishmentData? Data { get; set; }
    }
}

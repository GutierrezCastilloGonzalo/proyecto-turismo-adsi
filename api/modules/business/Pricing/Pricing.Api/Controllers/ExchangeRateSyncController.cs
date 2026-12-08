using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.ExchangeRates.Sync.Commands;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Application.ExchangeRates.Sync.Queries;
using Pricing.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/pricing/exchange-rates/sync")]
[Tags("ExchangeRates")]
[Authorize]
public sealed class ExchangeRateSyncController(ISender sender) : ControllerBase
{
    [HttpPost("preview")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Sync)]
    [EndpointSummary("Previsualizar sincronización de tipo de cambio")]
    [EndpointDescription(
        "Calcula el diff de cotizaciones del par contra la fuente que lo cubra (BCRP, Frankfurter o ExchangeRate-API) sin aplicar ningún cambio. Sin rango explícito, usa desde el último apply exitoso (o los últimos 7 días) hasta hoy. Sin par explícito, USD/PEN."
    )]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> Preview(
        [FromQuery] string? baseCurrencyCode,
        [FromQuery] string? targetCurrencyCode,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new PreviewExchangeRateSyncCommand(
                    baseCurrencyCode ?? "USD",
                    targetCurrencyCode ?? "PEN",
                    from,
                    to
                ),
                ct
            )
        );

    [HttpPost]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Sync)]
    [EndpointSummary("Aplicar sincronización de tipo de cambio")]
    [EndpointDescription(
        "Aplica las cotizaciones del par en el rango. Requiere el fingerprint devuelto por el último /preview; si la fuente cambió desde entonces, rechaza con 409."
    )]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> Apply(
        [FromBody] ApplyExchangeRateSyncRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ApplyExchangeRateSyncCommand(
                    request.From,
                    request.To,
                    request.ExpectedFingerprint,
                    request.BaseCurrencyCode ?? "USD",
                    request.TargetCurrencyCode ?? "PEN"
                ),
                ct
            )
        );

    [HttpGet("status")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Sync)]
    [EndpointSummary("Estado de la última sincronización")]
    [ProducesResponseType(typeof(ExchangeRateSyncRunResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExchangeRateSyncRunResponse?>> Status(
        [FromQuery] string? baseCurrencyCode,
        [FromQuery] string? targetCurrencyCode,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new GetExchangeRateSyncStatusQuery(baseCurrencyCode, targetCurrencyCode),
                ct
            )
        );

    [HttpGet("runs")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Sync)]
    [EndpointSummary("Historial de sincronizaciones")]
    [ProducesResponseType(
        typeof(PagedResponse<ExchangeRateSyncRunResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<PagedResponse<ExchangeRateSyncRunResponse>>> Runs(
        [FromQuery] GetExchangeRateSyncRunsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("source")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Sync)]
    [EndpointSummary("Qué fuente cubre un par")]
    [EndpointDescription(
        "Sin tocar la BD: dice qué fuente sincronizaría este par (BCRP, Frankfurter, ExchangeRate-API) o null si ninguna lo cubre y hay que cargarlo a mano."
    )]
    [ProducesResponseType(typeof(ExchangeRateSyncSourceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExchangeRateSyncSourceResponse>> Source(
        [FromQuery] string baseCurrencyCode,
        [FromQuery] string targetCurrencyCode,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new GetExchangeRateSyncSourceQuery(baseCurrencyCode, targetCurrencyCode),
                ct
            )
        );
}

public sealed record ApplyExchangeRateSyncRequest(
    DateOnly From,
    DateOnly To,
    string ExpectedFingerprint,
    string? BaseCurrencyCode = null,
    string? TargetCurrencyCode = null
);

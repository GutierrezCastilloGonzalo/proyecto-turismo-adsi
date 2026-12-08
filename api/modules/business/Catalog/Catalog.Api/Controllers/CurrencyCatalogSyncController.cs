using Auth.Api.Authorization;
using Catalog.Application.Currencies.Sync.Commands;
using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Application.Currencies.Sync.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/currencies/sync")]
[Tags("Currencies")]
[Authorize]
public sealed class CurrencyCatalogSyncController(ISender sender) : ControllerBase
{
    [HttpPost("preview")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Sync)]
    [EndpointSummary("Previsualizar sincronización ISO 4217")]
    [EndpointDescription(
        "Calcula el diff contra la fuente oficial ISO 4217 sin aplicar ningún cambio. Devuelve un fingerprint que hay que reenviar a /apply."
    )]
    [ProducesResponseType(typeof(CurrencyCatalogSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CurrencyCatalogSyncPreviewResponse>> Preview(
        CancellationToken ct
    ) => Ok(await sender.Send(new PreviewCurrencyCatalogCommand(), ct));

    [HttpPost]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Sync)]
    [EndpointSummary("Aplicar sincronización ISO 4217")]
    [EndpointDescription(
        "Aplica los cambios contra la fuente oficial ISO 4217. Requiere el fingerprint devuelto por el último /preview; si el catálogo cambió desde entonces, rechaza con 409."
    )]
    [ProducesResponseType(typeof(CurrencyCatalogSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CurrencyCatalogSyncPreviewResponse>> Apply(
        [FromBody] ApplyCurrencyCatalogSyncRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new ApplyCurrencyCatalogCommand(request.ExpectedFingerprint), ct));

    [HttpGet("status")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Sync)]
    [EndpointSummary("Estado de la última sincronización")]
    [ProducesResponseType(typeof(CurrencyCatalogSyncRunResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrencyCatalogSyncRunResponse?>> Status(CancellationToken ct) =>
        Ok(await sender.Send(new GetCurrencyCatalogSyncStatusQuery(), ct));

    [HttpGet("runs")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Sync)]
    [EndpointSummary("Historial de sincronizaciones")]
    [ProducesResponseType(
        typeof(PagedResponse<CurrencyCatalogSyncRunResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<PagedResponse<CurrencyCatalogSyncRunResponse>>> Runs(
        [FromQuery] GetCurrencyCatalogSyncRunsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));
}

public sealed record ApplyCurrencyCatalogSyncRequest(string ExpectedFingerprint);

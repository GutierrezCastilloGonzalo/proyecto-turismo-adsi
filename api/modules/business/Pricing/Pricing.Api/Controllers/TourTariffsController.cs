using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Application.Variants.Commands;
using Pricing.Application.Variants.Dtos;
using Pricing.Application.Variants.Queries;
using Pricing.Domain.Authorization.Resources;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/tours/{tourId:guid}/tariff")]
[Tags("TourTariffs")]
[Authorize]
public sealed class TourTariffsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourTariffResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourTariffResponse>> Get(Guid tourId, CancellationToken ct) =>
        Ok(await sender.Send(new GetTourTariffQuery(tourId), ct));

    /// <summary>
    /// Sólo lectura: no guarda nada. El admin revisa el desglose y recién decide si lo aplica
    /// con <see cref="Upsert"/>.
    /// </summary>
    [HttpGet("base-price-suggestion")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourTariffBasePriceSuggestionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourTariffBasePriceSuggestionResponse>> GetBasePriceSuggestion(
        Guid tourId,
        [FromQuery] Guid targetCurrencyId,
        [FromQuery] DateOnly asOfDate,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new GetTourTariffBasePriceSuggestionQuery(tourId, targetCurrencyId, asOfDate),
                ct
            )
        );

    /// <summary>
    /// Vista previa de la tasa de HOY para un par que el tour necesita (moneda de sus costos →
    /// moneda del cálculo). Acotado al tarifario: no requiere el permiso general de sincronizar.
    /// </summary>
    [HttpPost("exchange-rates/sync/preview")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Update)]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> PreviewExchangeRateSync(
        Guid tourId,
        [FromQuery] string baseCurrencyCode,
        [FromQuery] string targetCurrencyCode,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new PreviewTourTariffExchangeRateSyncCommand(
                    tourId,
                    baseCurrencyCode,
                    targetCurrencyCode
                ),
                ct
            )
        );

    /// <summary>Aplica la tasa previsualizada. Requiere el fingerprint del preview.</summary>
    [HttpPost("exchange-rates/sync")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Update)]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> ApplyExchangeRateSync(
        Guid tourId,
        [FromBody] ApplyTourTariffExchangeRateSyncRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ApplyTourTariffExchangeRateSyncCommand(
                    tourId,
                    request.BaseCurrencyCode,
                    request.TargetCurrencyCode,
                    request.Date,
                    request.ExpectedFingerprint
                ),
                ct
            )
        );

    /// <summary>Upsert: la cabecera es 1:1 con el tour, así que crear y editar es la misma acción.</summary>
    [HttpPut]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(TourTariffResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourTariffResponse>> Upsert(
        Guid tourId,
        [FromBody] UpsertTourTariffRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpsertTourTariffCommand(
                    tourId,
                    request.BasePrice,
                    request.CurrencyId,
                    request.BasePriceSource,
                    request.CalculatedBasePrice
                ),
                ct
            )
        );

    /// <summary>
    /// Copia el tarifario completo de otro tour (base, ejes, valores, variantes y tramos) con un
    /// ajuste porcentual opcional. Reemplaza la clonación masiva de tarifas del modelo anterior.
    /// </summary>
    [HttpPost("copy")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(TourTariffResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourTariffResponse>> Copy(
        Guid tourId,
        [FromBody] CopyTourTariffRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new CopyTourTariffCommand(
                    tourId,
                    request.SourceTourId,
                    request.PercentageAdjustment
                ),
                ct
            )
        );
}

public sealed record ApplyTourTariffExchangeRateSyncRequest(
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    DateOnly Date,
    string ExpectedFingerprint
);

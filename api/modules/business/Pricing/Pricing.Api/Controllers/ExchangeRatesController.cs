using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.ExchangeRates.Commands;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Application.ExchangeRates.Queries;
using Pricing.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/pricing/exchange-rates")]
[Tags("ExchangeRates")]
[Authorize]
public sealed class ExchangeRatesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.ViewResource)]
    [EndpointSummary("Listar tipos de cambio")]
    [EndpointDescription(
        "Obtiene una lista paginada del historial de tipos de cambio diarios. Permite filtrar por ID de moneda o código, rango de fechas y estado de actividad."
    )]
    [ProducesResponseType(typeof(PagedResponse<ExchangeRateResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ExchangeRateResponse>>> List(
        [FromQuery] GetExchangeRatesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("latest")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.ViewResource)]
    [EndpointSummary("Obtener última cotización vigente")]
    [EndpointDescription(
        "Consulta el tipo de cambio activo más reciente para un par de monedas específico (por ID o código ISO). Opcionalmente permite indicar una fecha límite 'upToDate' para cotizaciones históricas."
    )]
    [ProducesResponseType(typeof(ExchangeRateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExchangeRateResponse>> GetLatest(
        [FromQuery] string? baseCurrency,
        [FromQuery] string? targetCurrency,
        [FromQuery] Guid? baseCurrencyId,
        [FromQuery] Guid? targetCurrencyId,
        [FromQuery] DateOnly? upToDate,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new GetLatestExchangeRateQuery(
                    baseCurrency,
                    targetCurrency,
                    baseCurrencyId,
                    targetCurrencyId,
                    upToDate
                ),
                ct
            )
        );

    [HttpGet("{exchangeRateId:guid}")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.ViewResource)]
    [EndpointSummary("Obtener detalle de tipo de cambio")]
    [EndpointDescription(
        "Obtiene la información detallada de un registro de tipo de cambio por su identificador único UUID."
    )]
    [ProducesResponseType(typeof(ExchangeRateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExchangeRateResponse>> Get(
        Guid exchangeRateId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetExchangeRateByIdQuery(exchangeRateId), ct));

    [HttpPost]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Create)]
    [EndpointSummary("Registrar nuevo tipo de cambio")]
    [EndpointDescription(
        "Registra la cotización de compra y venta para un par de monedas oficiales por su identificador UUID en una fecha determinada."
    )]
    [ProducesResponseType(typeof(ExchangeRateResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateResponse>> Create(
        [FromBody] CreateExchangeRateRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateExchangeRateCommand(
                request.RateDate,
                request.BaseCurrencyId,
                request.TargetCurrencyId,
                request.BuyRate,
                request.SellRate
            ),
            ct
        );
        return Created($"/api/pricing/exchange-rates/{response.Id}", response);
    }

    [HttpPut("{exchangeRateId:guid}")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Update)]
    [EndpointSummary("Actualizar tasas de cambio")]
    [EndpointDescription("Modifica las tasas de compra y venta de un tipo de cambio existente.")]
    [ProducesResponseType(typeof(ExchangeRateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExchangeRateResponse>> Update(
        Guid exchangeRateId,
        [FromBody] UpdateExchangeRateRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateExchangeRateCommand(exchangeRateId, request.BuyRate, request.SellRate),
                ct
            )
        );

    [HttpDelete("{exchangeRateId:guid}")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Delete)]
    [EndpointSummary("Eliminar tipo de cambio (bloqueado)")]
    [EndpointDescription(
        "El borrado físico está bloqueado para conservar el historial: responde 409. "
            + "Usar deactivate para un borrado lógico."
    )]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid exchangeRateId,
        CancellationToken ct
    )
    {
        await Task.CompletedTask;
        return Conflict(
            new MessageResponse(
                "El borrado físico está bloqueado para conservar el historial: usar deactivate."
            )
        );
    }

    [HttpPut("{exchangeRateId:guid}/deactivate")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Archive)]
    [EndpointSummary("Desactivar tipo de cambio")]
    [EndpointDescription(
        "Realiza un borrado lógico (soft-delete) marcando el tipo de cambio como inactivo para que no sea considerado en nuevas cotizaciones."
    )]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid exchangeRateId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateExchangeRateCommand(exchangeRateId), ct);
        return Ok(new MessageResponse("Tipo de cambio desactivado."));
    }

    [HttpPut("{exchangeRateId:guid}/activate")]
    [AuthorizePermission("ExchangeRate", ExchangeRateResource.Actions.Archive)]
    [EndpointSummary("Reactivar tipo de cambio")]
    [EndpointDescription("Restaura un tipo de cambio previamente desactivado.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid exchangeRateId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateExchangeRateCommand(exchangeRateId), ct);
        return Ok(new MessageResponse("Tipo de cambio activado."));
    }
}

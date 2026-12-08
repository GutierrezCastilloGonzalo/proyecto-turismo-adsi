using Auth.Api.Authorization;
using Catalog.Application.Currencies.Commands;
using Catalog.Application.Currencies.Dtos;
using Catalog.Application.Currencies.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/currencies")]
[Tags("Currencies")]
[Authorize]
public sealed class CurrenciesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Currency", CurrencyResource.Actions.ViewResource)]
    [EndpointSummary("Listar monedas oficiales")]
    [EndpointDescription(
        "Obtiene la lista paginada del catálogo de monedas ISO 4217 soportadas por el sistema."
    )]
    [ProducesResponseType(typeof(PagedResponse<CurrencyResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CurrencyResponse>>> List(
        [FromQuery] GetCurrenciesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{currencyId:guid}")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.ViewResource)]
    [EndpointSummary("Obtener detalle de moneda")]
    [EndpointDescription(
        "Obtiene la información de una moneda por su ID único (código ISO, nombre, símbolo y estado)."
    )]
    [ProducesResponseType(typeof(CurrencyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CurrencyResponse>> Get(Guid currencyId, CancellationToken ct) =>
        Ok(await sender.Send(new GetCurrencyByIdQuery(currencyId), ct));

    [HttpPost]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Create)]
    [EndpointSummary("Registrar nueva moneda")]
    [EndpointDescription("Registra una nueva moneda ISO 4217 en el catálogo del sistema.")]
    [ProducesResponseType(typeof(CurrencyResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CurrencyResponse>> Create(
        [FromBody] CreateCurrencyRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateCurrencyCommand(request.Code, request.Name, request.Symbol),
            ct
        );
        return Created($"/api/currencies/{response.Id}", response);
    }

    [HttpPut("{currencyId:guid}")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Update)]
    [EndpointSummary("Actualizar moneda")]
    [EndpointDescription(
        "Modifica los datos descriptivos (nombre o símbolo) de una moneda existente."
    )]
    [ProducesResponseType(typeof(CurrencyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CurrencyResponse>> Update(
        Guid currencyId,
        [FromBody] UpdateCurrencyRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateCurrencyCommand(currencyId, request.Name, request.Symbol),
                ct
            )
        );

    [HttpDelete("{currencyId:guid}")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Delete)]
    [EndpointSummary("Eliminar moneda")]
    [EndpointDescription("Elimina una moneda si no tiene registros dependientes en el sistema.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid currencyId, CancellationToken ct)
    {
        await sender.Send(new DeleteCurrencyCommand(currencyId), ct);
        return Ok(new MessageResponse("Moneda eliminada."));
    }

    [HttpPut("{currencyId:guid}/deactivate")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Archive)]
    [EndpointSummary("Desactivar moneda")]
    [EndpointDescription(
        "Desactiva lógicamente una moneda para ocultarla de nuevos formularios y selecciones."
    )]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid currencyId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateCurrencyCommand(currencyId), ct);
        return Ok(new MessageResponse("Moneda desactivada."));
    }

    [HttpPut("{currencyId:guid}/activate")]
    [AuthorizePermission("Currency", CurrencyResource.Actions.Archive)]
    [EndpointSummary("Reactivar moneda")]
    [EndpointDescription("Reactiva una moneda previamente desactivada.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid currencyId, CancellationToken ct)
    {
        await sender.Send(new ActivateCurrencyCommand(currencyId), ct);
        return Ok(new MessageResponse("Moneda activada."));
    }
}

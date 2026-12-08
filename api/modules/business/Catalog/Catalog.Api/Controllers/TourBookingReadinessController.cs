using Auth.Api.Authorization;
using Catalog.Application.Tours.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Resumen agregado para la hoja de ruta del admin — mismo permiso que los 4 endpoints que
/// reemplaza para ese propósito (itinerarios, imágenes, servicios, recomendaciones); esos
/// endpoints siguen existiendo tal cual, cada pestaña los sigue usando para su propio detalle.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/booking-readiness")]
[Tags("Tours")]
[Authorize]
public sealed class TourBookingReadinessController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourBookingReadinessResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourBookingReadinessResponse>> Get(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourBookingReadinessQuery(tourId), ct));
}

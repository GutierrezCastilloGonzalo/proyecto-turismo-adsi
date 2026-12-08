using Auth.Api.Authorization;
using Catalog.Application.TourCategoryLinks.Commands;
using Catalog.Application.TourCategoryLinks.Dtos;
using Catalog.Application.TourCategoryLinks.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Categorías asociadas a un tour. Los permisos son los de Tour: es contenido del tour.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/categories")]
[Tags("Categorías del tour")]
[Authorize]
public sealed class TourCategoryLinksController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourCategoryLinkResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourCategoryLinkResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourCategoryLinksQuery(tourId), ct));

    [HttpPut]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Set(
        Guid tourId,
        [FromBody] SetTourCategoriesRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new SetTourCategoriesCommand(tourId, request.TourCategoryIds), ct);
        return Ok(new MessageResponse("Categorías del tour actualizadas."));
    }
}

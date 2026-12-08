using Auth.Api.Authorization;
using Catalog.Application.TourRecommendations.Commands;
using Catalog.Application.TourRecommendations.Dtos;
using Catalog.Application.TourRecommendations.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Recomendaciones asociadas a un tour. Los permisos son los de Tour: es contenido del tour.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/recommendations")]
[Tags("Recomendaciones del tour")]
[Authorize]
public sealed class TourRecommendationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourRecommendationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourRecommendationResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourRecommendationsQuery(tourId), ct));

    [HttpPut]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Set(
        Guid tourId,
        [FromBody] SetTourRecommendationsRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new SetTourRecommendationsCommand(tourId, request.RecommendationIds), ct);
        return Ok(new MessageResponse("Recomendaciones del tour actualizadas."));
    }
}

using Auth.Api.Authorization;
using Catalog.Application.TourTags.Commands;
using Catalog.Application.TourTags.Dtos;
using Catalog.Application.TourTags.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Tags asociados a un tour. Los permisos son los de Tour: es contenido del tour.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/tags")]
[Tags("Tags del tour")]
[Authorize]
public sealed class TourTagsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourTagResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourTagResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourTagsQuery(tourId), ct));

    [HttpPut]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Set(
        Guid tourId,
        [FromBody] SetTourTagsRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new SetTourTagsCommand(tourId, request.TagIds), ct);
        return Ok(new MessageResponse("Tags del tour actualizados."));
    }
}

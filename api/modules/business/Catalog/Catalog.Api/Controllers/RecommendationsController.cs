using Auth.Api.Authorization;
using Catalog.Application.Recommendations.Commands;
using Catalog.Application.Recommendations.Dtos;
using Catalog.Application.Recommendations.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/recommendations")]
[Tags("Recommendations")]
[Authorize]
public sealed class RecommendationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<RecommendationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<RecommendationResponse>>> List(
        [FromQuery] GetRecommendationsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{recommendationId:guid}")]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(RecommendationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RecommendationResponse>> Get(
        Guid recommendationId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetRecommendationByIdQuery(recommendationId), ct));

    [HttpPost]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.Create)]
    [ProducesResponseType(typeof(RecommendationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<RecommendationResponse>> Create(
        [FromBody] CreateRecommendationRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateRecommendationCommand(request.Name), ct);
        return Created($"/api/recommendations/{response.Id}", response);
    }

    [HttpPut("{recommendationId:guid}")]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.Update)]
    [ProducesResponseType(typeof(RecommendationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RecommendationResponse>> Update(
        Guid recommendationId,
        [FromBody] UpdateRecommendationRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateRecommendationCommand(recommendationId, request.Name), ct));

    [HttpDelete("{recommendationId:guid}")]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid recommendationId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteRecommendationCommand(recommendationId), ct);
        return Ok(new MessageResponse("Recomendación eliminada."));
    }

    [HttpPut("{recommendationId:guid}/deactivate")]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid recommendationId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateRecommendationCommand(recommendationId), ct);
        return Ok(new MessageResponse("Recomendación desactivada."));
    }

    [HttpPut("{recommendationId:guid}/activate")]
    [AuthorizePermission("Recommendation", RecommendationResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid recommendationId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateRecommendationCommand(recommendationId), ct);
        return Ok(new MessageResponse("Recomendación activada."));
    }
}

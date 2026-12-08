using Auth.Api.Authorization;
using Catalog.Application.TourCategories.Commands;
using Catalog.Application.TourCategories.Dtos;
using Catalog.Application.TourCategories.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/tour-categories")]
[Tags("TourCategories")]
[Authorize]
public sealed class TourCategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<TourCategoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<TourCategoryResponse>>> List(
        [FromQuery] GetTourCategoriesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{tourCategoryId:guid}")]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourCategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourCategoryResponse>> Get(
        Guid tourCategoryId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourCategoryByIdQuery(tourCategoryId), ct));

    [HttpPost]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.Create)]
    [ProducesResponseType(typeof(TourCategoryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourCategoryResponse>> Create(
        [FromBody] CreateTourCategoryRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateTourCategoryCommand(request.Name), ct);
        return Created($"/api/tour-categories/{response.Id}", response);
    }

    [HttpPut("{tourCategoryId:guid}")]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.Update)]
    [ProducesResponseType(typeof(TourCategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourCategoryResponse>> Update(
        Guid tourCategoryId,
        [FromBody] UpdateTourCategoryRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateTourCategoryCommand(tourCategoryId, request.Name), ct));

    [HttpDelete("{tourCategoryId:guid}")]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid tourCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteTourCategoryCommand(tourCategoryId), ct);
        return Ok(new MessageResponse("Categoría eliminada."));
    }

    [HttpPut("{tourCategoryId:guid}/deactivate")]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid tourCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateTourCategoryCommand(tourCategoryId), ct);
        return Ok(new MessageResponse("Categoría desactivada."));
    }

    [HttpPut("{tourCategoryId:guid}/activate")]
    [AuthorizePermission("TourCategory", TourCategoryResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid tourCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateTourCategoryCommand(tourCategoryId), ct);
        return Ok(new MessageResponse("Categoría activada."));
    }
}

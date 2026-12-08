using Auth.Api.Authorization;
using Catalog.Application.Tags.Commands;
using Catalog.Application.Tags.Dtos;
using Catalog.Application.Tags.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/tags")]
[Tags("Tags")]
[Authorize]
public sealed class TagsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tag", TagResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<TagResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<TagResponse>>> List(
        [FromQuery] GetTagsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{tagId:guid}")]
    [AuthorizePermission("Tag", TagResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TagResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TagResponse>> Get(Guid tagId, CancellationToken ct) =>
        Ok(await sender.Send(new GetTagByIdQuery(tagId), ct));

    [HttpPost]
    [AuthorizePermission("Tag", TagResource.Actions.Create)]
    [ProducesResponseType(typeof(TagResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TagResponse>> Create(
        [FromBody] CreateTagRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateTagCommand(request.Name), ct);
        return Created($"/api/tags/{response.Id}", response);
    }

    [HttpPut("{tagId:guid}")]
    [AuthorizePermission("Tag", TagResource.Actions.Update)]
    [ProducesResponseType(typeof(TagResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TagResponse>> Update(
        Guid tagId,
        [FromBody] UpdateTagRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateTagCommand(tagId, request.Name), ct));

    [HttpDelete("{tagId:guid}")]
    [AuthorizePermission("Tag", TagResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid tagId, CancellationToken ct)
    {
        await sender.Send(new DeleteTagCommand(tagId), ct);
        return Ok(new MessageResponse("Tag eliminado."));
    }

    [HttpPut("{tagId:guid}/deactivate")]
    [AuthorizePermission("Tag", TagResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(Guid tagId, CancellationToken ct)
    {
        await sender.Send(new DeactivateTagCommand(tagId), ct);
        return Ok(new MessageResponse("Tag desactivado."));
    }

    [HttpPut("{tagId:guid}/activate")]
    [AuthorizePermission("Tag", TagResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid tagId, CancellationToken ct)
    {
        await sender.Send(new ActivateTagCommand(tagId), ct);
        return Ok(new MessageResponse("Tag activado."));
    }
}

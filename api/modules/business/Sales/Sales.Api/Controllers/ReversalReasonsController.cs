using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.ReversalReasons.Commands;
using Sales.Application.ReversalReasons.Dtos;
using Sales.Application.ReversalReasons.Queries;
using Sales.Domain.Authorization.Resources;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/reversal-reasons")]
[Tags("ReversalReasons")]
[Authorize]
public sealed class ReversalReasonsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("ReversalReason", ReversalReasonResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<ReversalReasonResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReversalReasonResponse>>> List(
        [FromQuery] bool includeInactive,
        CancellationToken ct
    ) => Ok(await sender.Send(new SearchReversalReasonsQuery(includeInactive), ct));

    [HttpPost]
    [AuthorizePermission("ReversalReason", ReversalReasonResource.Actions.Create)]
    [ProducesResponseType(typeof(ReversalReasonResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReversalReasonResponse>> Create(
        [FromBody] CreateReversalReasonRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateReversalReasonCommand(request.Name), ct);
        return Created($"/api/reversal-reasons/{response.Id}", response);
    }

    [HttpPut("{id:guid}")]
    [AuthorizePermission("ReversalReason", ReversalReasonResource.Actions.Update)]
    [ProducesResponseType(typeof(ReversalReasonResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReversalReasonResponse>> Update(
        Guid id,
        [FromBody] UpdateReversalReasonRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateReversalReasonCommand(id, request.Name), ct));

    [HttpPatch("{id:guid}/toggle")]
    [AuthorizePermission("ReversalReason", ReversalReasonResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Toggle(
        Guid id,
        [FromBody] ToggleReversalReasonRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new ToggleReversalReasonCommand(id, request.IsActive), ct);
        return NoContent();
    }
}

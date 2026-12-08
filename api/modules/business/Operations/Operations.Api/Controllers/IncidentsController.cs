using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Operations.Application.Incidents.Commands;
using Operations.Application.Incidents.Dtos;
using Operations.Application.Incidents.Queries;
using Operations.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Operations.Api.Controllers;

/// <summary>El libro de reclamaciones: imprevistos operativos y su sobrecosto real.</summary>
[ApiController]
[Route("api/incidents")]
[Tags("Incidencias")]
[Authorize]
public sealed class IncidentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Incident", IncidentResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<IncidentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<IncidentResponse>>> List(
        [FromQuery] GetIncidentsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpPost]
    [AuthorizePermission("Incident", IncidentResource.Actions.Create)]
    [ProducesResponseType(typeof(IncidentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<IncidentResponse>> Create(
        [FromBody] CreateIncidentRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateIncidentCommand(
                request.BookingId,
                request.DepartureId,
                request.PassengerId,
                request.IncidentType,
                request.Description,
                request.IncidentCost,
                request.Currency,
                request.ResponsiblePerson
            ),
            ct
        );
        return Created($"/api/incidents/{response.Id}", response);
    }

    [HttpPatch("{id:guid}/status")]
    [AuthorizePermission("Incident", IncidentResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(IncidentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<IncidentResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateIncidentStatusRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateIncidentStatusCommand(
                    id,
                    request.Status,
                    request.ActionTaken,
                    request.IncidentCost,
                    request.Currency
                ),
                ct
            )
        );
}

using Auth.Api.Authorization;
using Catalog.Application.Services.Commands;
using Catalog.Application.Services.Dtos;
using Catalog.Application.Services.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/services")]
[Tags("Services")]
[Authorize]
public sealed class ServicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Service", ServiceResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<ServiceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ServiceResponse>>> List(
        [FromQuery] GetServicesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{serviceId:guid}")]
    [AuthorizePermission("Service", ServiceResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ServiceResponse>> Get(Guid serviceId, CancellationToken ct) =>
        Ok(await sender.Send(new GetServiceByIdQuery(serviceId), ct));

    [HttpPost]
    [AuthorizePermission("Service", ServiceResource.Actions.Create)]
    [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ServiceResponse>> Create(
        [FromBody] CreateServiceRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateServiceCommand(request.Name, request.ServiceType),
            ct
        );
        return Created($"/api/services/{response.Id}", response);
    }

    [HttpPut("{serviceId:guid}")]
    [AuthorizePermission("Service", ServiceResource.Actions.Update)]
    [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ServiceResponse>> Update(
        Guid serviceId,
        [FromBody] UpdateServiceRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateServiceCommand(serviceId, request.Name, request.ServiceType),
                ct
            )
        );

    [HttpDelete("{serviceId:guid}")]
    [AuthorizePermission("Service", ServiceResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid serviceId, CancellationToken ct)
    {
        await sender.Send(new DeleteServiceCommand(serviceId), ct);
        return Ok(new MessageResponse("Servicio eliminado."));
    }

    [HttpPut("{serviceId:guid}/deactivate")]
    [AuthorizePermission("Service", ServiceResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid serviceId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateServiceCommand(serviceId), ct);
        return Ok(new MessageResponse("Servicio desactivado."));
    }

    [HttpPut("{serviceId:guid}/activate")]
    [AuthorizePermission("Service", ServiceResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid serviceId, CancellationToken ct)
    {
        await sender.Send(new ActivateServiceCommand(serviceId), ct);
        return Ok(new MessageResponse("Servicio activado."));
    }
}

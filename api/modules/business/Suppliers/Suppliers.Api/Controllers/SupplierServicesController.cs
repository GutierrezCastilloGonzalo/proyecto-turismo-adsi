using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Suppliers.Application.SupplierServices.Commands;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Application.SupplierServices.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

[ApiController]
[Route("api/suppliers/{supplierId:guid}/services")]
[Tags("SupplierServices")]
[Authorize]
public sealed class SupplierServicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<SupplierServiceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupplierServiceResponse>>> List(
        Guid supplierId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetSupplierServicesQuery(supplierId), ct));

    [HttpPost]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.Create)]
    [ProducesResponseType(typeof(SupplierServiceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<SupplierServiceResponse>> Create(
        Guid supplierId,
        [FromBody] CreateSupplierServiceRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateSupplierServiceCommand(
                supplierId,
                request.ServiceId,
                request.NetCost,
                request.CurrencyId
            ),
            ct
        );
        return Created($"/api/suppliers/{supplierId}/services/{response.ServiceId}", response);
    }

    [HttpPut("{serviceId:guid}")]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.Update)]
    [ProducesResponseType(typeof(SupplierServiceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierServiceResponse>> Update(
        Guid supplierId,
        Guid serviceId,
        [FromBody] UpdateSupplierServiceRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateSupplierServiceCommand(
                    supplierId,
                    serviceId,
                    request.NetCost,
                    request.CurrencyId
                ),
                ct
            )
        );

    [HttpDelete("{serviceId:guid}")]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid supplierId,
        Guid serviceId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteSupplierServiceCommand(supplierId, serviceId), ct);
        return Ok(new MessageResponse("Tarifa de compra eliminada."));
    }
}

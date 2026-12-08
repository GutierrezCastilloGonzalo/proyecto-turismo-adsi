using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Application.SupplierServices.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

[ApiController]
[Route("api/services/{serviceId:guid}/suppliers")]
[Tags("SupplierServices")]
[Authorize]
public sealed class ServiceSuppliersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("SupplierService", SupplierServiceResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<SupplierServiceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupplierServiceResponse>>> List(
        Guid serviceId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetSupplierServicesByServiceQuery(serviceId), ct));
}

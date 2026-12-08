using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Application.Suppliers.Commands;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Application.Suppliers.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
[Tags("Suppliers")]
[Authorize]
public sealed class SuppliersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Supplier", SupplierResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<SupplierResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SupplierResponse>>> List(
        [FromQuery] GetSuppliersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{supplierId:guid}")]
    [AuthorizePermission("Supplier", SupplierResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(SupplierResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierResponse>> Get(Guid supplierId, CancellationToken ct) =>
        Ok(await sender.Send(new GetSupplierByIdQuery(supplierId), ct));

    [HttpPost]
    [AuthorizePermission("Supplier", SupplierResource.Actions.Create)]
    [ProducesResponseType(typeof(SupplierResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<SupplierResponse>> Create(
        [FromBody] CreateSupplierRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateSupplierCommand(
                request.Kind,
                request.DisplayName,
                request.CategoryId,
                request.DocumentType,
                request.DocumentNumber,
                request.Phones,
                request.Emails,
                request.Addresses
            ),
            ct
        );
        return Created($"/api/suppliers/{response.Id}", response);
    }

    [HttpPut("{supplierId:guid}")]
    [AuthorizePermission("Supplier", SupplierResource.Actions.Update)]
    [ProducesResponseType(typeof(SupplierResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierResponse>> Update(
        Guid supplierId,
        [FromBody] UpdateSupplierRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateSupplierCommand(
                    supplierId,
                    request.Kind,
                    request.DisplayName,
                    request.CategoryId,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.Phones,
                    request.Emails,
                    request.Addresses
                ),
                ct
            )
        );

    [HttpDelete("{supplierId:guid}")]
    [AuthorizePermission("Supplier", SupplierResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid supplierId, CancellationToken ct)
    {
        await sender.Send(new DeleteSupplierCommand(supplierId), ct);
        return Ok(new MessageResponse("Proveedor eliminado."));
    }

    [HttpPut("{supplierId:guid}/deactivate")]
    [AuthorizePermission("Supplier", SupplierResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid supplierId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateSupplierCommand(supplierId), ct);
        return Ok(new MessageResponse("Proveedor desactivado."));
    }

    [HttpPut("{supplierId:guid}/activate")]
    [AuthorizePermission("Supplier", SupplierResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid supplierId, CancellationToken ct)
    {
        await sender.Send(new ActivateSupplierCommand(supplierId), ct);
        return Ok(new MessageResponse("Proveedor activado."));
    }
}

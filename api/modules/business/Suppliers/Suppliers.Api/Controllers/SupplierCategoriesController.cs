using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;
using Suppliers.Application.SupplierCategories.Commands;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Application.SupplierCategories.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

[ApiController]
[Route("api/supplier-categories")]
[Tags("SupplierCategories")]
[Authorize]
public sealed class SupplierCategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<SupplierCategoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SupplierCategoryResponse>>> List(
        [FromQuery] GetSupplierCategoriesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{supplierCategoryId:guid}")]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(SupplierCategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierCategoryResponse>> Get(
        Guid supplierCategoryId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetSupplierCategoryByIdQuery(supplierCategoryId), ct));

    [HttpPost]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.Create)]
    [ProducesResponseType(typeof(SupplierCategoryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<SupplierCategoryResponse>> Create(
        [FromBody] CreateSupplierCategoryRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateSupplierCategoryCommand(request.Name, request.ColorHex),
            ct
        );
        return Created($"/api/supplier-categories/{response.Id}", response);
    }

    [HttpPut("{supplierCategoryId:guid}")]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.Update)]
    [ProducesResponseType(typeof(SupplierCategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierCategoryResponse>> Update(
        Guid supplierCategoryId,
        [FromBody] UpdateSupplierCategoryRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateSupplierCategoryCommand(
                    supplierCategoryId,
                    request.Name,
                    request.ColorHex
                ),
                ct
            )
        );

    [HttpDelete("{supplierCategoryId:guid}")]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid supplierCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteSupplierCategoryCommand(supplierCategoryId), ct);
        return Ok(new MessageResponse("Categoría eliminada."));
    }

    [HttpPut("{supplierCategoryId:guid}/deactivate")]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid supplierCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateSupplierCategoryCommand(supplierCategoryId), ct);
        return Ok(new MessageResponse("Categoría desactivada."));
    }

    [HttpPut("{supplierCategoryId:guid}/activate")]
    [AuthorizePermission("SupplierCategory", SupplierCategoryResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid supplierCategoryId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateSupplierCategoryCommand(supplierCategoryId), ct);
        return Ok(new MessageResponse("Categoría activada."));
    }
}

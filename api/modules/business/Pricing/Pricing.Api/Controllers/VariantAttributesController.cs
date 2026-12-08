using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.Variants.Commands;
using Pricing.Application.Variants.Dtos;
using Pricing.Application.Variants.Queries;
using Pricing.Domain.Authorization.Resources;

namespace Pricing.Api.Controllers;

[ApiController]
[Route("api/variant-attributes")]
[Tags("VariantAttributes")]
[Authorize]
public sealed class VariantAttributesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<VariantAttributeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VariantAttributeResponse>>> List(
        [FromQuery] bool? isActive,
        CancellationToken ct
    ) => Ok(await sender.Send(new ListVariantAttributesQuery(isActive), ct));

    [HttpPost]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Create)]
    [ProducesResponseType(typeof(VariantAttributeResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<VariantAttributeResponse>> Create(
        [FromBody] CreateVariantAttributeRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateVariantAttributeCommand(request.Code, request.Name),
            ct
        );
        return Created($"/api/variant-attributes/{response.Id}", response);
    }

    [HttpPut("{attributeId:guid}")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Update)]
    [ProducesResponseType(typeof(VariantAttributeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<VariantAttributeResponse>> Update(
        Guid attributeId,
        [FromBody] UpdateVariantAttributeRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateVariantAttributeCommand(attributeId, request.Code, request.Name),
                ct
            )
        );

    [HttpPatch("{attributeId:guid}/deactivate")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid attributeId, CancellationToken ct)
    {
        await sender.Send(new DeactivateVariantAttributeCommand(attributeId), ct);
        return NoContent();
    }

    [HttpPatch("{attributeId:guid}/activate")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid attributeId, CancellationToken ct)
    {
        await sender.Send(new ActivateVariantAttributeCommand(attributeId), ct);
        return NoContent();
    }

    [HttpGet("{attributeId:guid}/values")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<VariantAttributeValueResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<IReadOnlyList<VariantAttributeValueResponse>>> ListValues(
        Guid attributeId,
        CancellationToken ct
    ) => Ok(await sender.Send(new ListVariantAttributeValuesQuery(attributeId), ct));

    [HttpPost("{attributeId:guid}/values")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Create)]
    [ProducesResponseType(typeof(VariantAttributeValueResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<VariantAttributeValueResponse>> CreateValue(
        Guid attributeId,
        [FromBody] CreateVariantAttributeValueRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateVariantAttributeValueCommand(attributeId, request.Code, request.Name),
            ct
        );
        return Created($"/api/variant-attribute-values/{response.Id}", response);
    }
}

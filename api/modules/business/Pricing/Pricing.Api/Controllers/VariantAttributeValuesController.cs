using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.Variants.Commands;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Authorization.Resources;

namespace Pricing.Api.Controllers;

/// <summary>
/// El alta cuelga del atributo (<c>api/variant-attributes/{id}/values</c>); acá viven las
/// operaciones sobre un valor ya existente, que se identifican solo por su id.
/// </summary>
[ApiController]
[Route("api/variant-attribute-values")]
[Tags("VariantAttributeValues")]
[Authorize]
public sealed class VariantAttributeValuesController(ISender sender) : ControllerBase
{
    [HttpPut("{valueId:guid}")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Update)]
    [ProducesResponseType(typeof(VariantAttributeValueResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<VariantAttributeValueResponse>> Update(
        Guid valueId,
        [FromBody] UpdateVariantAttributeValueRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateVariantAttributeValueCommand(valueId, request.Code, request.Name),
                ct
            )
        );

    [HttpPatch("{valueId:guid}/deactivate")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid valueId, CancellationToken ct)
    {
        await sender.Send(new DeactivateVariantAttributeValueCommand(valueId), ct);
        return NoContent();
    }

    [HttpPatch("{valueId:guid}/activate")]
    [AuthorizePermission("VariantAttribute", VariantAttributeResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid valueId, CancellationToken ct)
    {
        await sender.Send(new ActivateVariantAttributeValueCommand(valueId), ct);
        return NoContent();
    }
}

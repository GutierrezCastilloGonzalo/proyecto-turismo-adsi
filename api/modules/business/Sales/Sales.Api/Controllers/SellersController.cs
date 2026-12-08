using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Dtos;
using Sales.Application.Sellers.Commands;
using Sales.Application.Sellers.Dtos;
using Sales.Application.Sellers.Queries;
using Sales.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/sellers")]
[Tags("Sellers")]
[Authorize]
public sealed class SellersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Seller", SellerResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<SellerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SellerResponse>>> List(
        [FromQuery] GetSellersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    /// <summary>Asesor ligado a la cuenta autenticada, si tiene uno — sin permiso extra (como identity-lookup).</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(SellerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SellerResponse?>> GetMine(CancellationToken ct) =>
        Ok(await sender.Send(new GetMySellerQuery(), ct));

    [HttpGet("{sellerId:guid}")]
    [AuthorizePermission("Seller", SellerResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(SellerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SellerResponse>> Get(Guid sellerId, CancellationToken ct) =>
        Ok(await sender.Send(new GetSellerByIdQuery(sellerId), ct));

    [HttpPost]
    [AuthorizePermission("Seller", SellerResource.Actions.Create)]
    [ProducesResponseType(typeof(SellerResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<SellerResponse>> Create(
        [FromBody] CreateSellerRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateSellerCommand(
                request.DisplayName,
                request.DocumentType,
                request.DocumentNumber,
                request.AccountId,
                request.Phones,
                request.Emails,
                request.Addresses
            ),
            ct
        );
        return Created($"/api/sellers/{response.Id}", response);
    }

    [HttpPut("{sellerId:guid}")]
    [AuthorizePermission("Seller", SellerResource.Actions.Update)]
    [ProducesResponseType(typeof(SellerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SellerResponse>> Update(
        Guid sellerId,
        [FromBody] UpdateSellerRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateSellerCommand(
                    sellerId,
                    request.DisplayName,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.AccountId,
                    request.Phones,
                    request.Emails,
                    request.Addresses
                ),
                ct
            )
        );

    [HttpDelete("{sellerId:guid}")]
    [AuthorizePermission("Seller", SellerResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid sellerId, CancellationToken ct)
    {
        await sender.Send(new DeleteSellerCommand(sellerId), ct);
        return Ok(new MessageResponse("Asesor eliminado."));
    }

    [HttpPut("{sellerId:guid}/deactivate")]
    [AuthorizePermission("Seller", SellerResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(Guid sellerId, CancellationToken ct)
    {
        await sender.Send(new DeactivateSellerCommand(sellerId), ct);
        return Ok(new MessageResponse("Asesor desactivado."));
    }

    [HttpPut("{sellerId:guid}/activate")]
    [AuthorizePermission("Seller", SellerResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid sellerId, CancellationToken ct)
    {
        await sender.Send(new ActivateSellerCommand(sellerId), ct);
        return Ok(new MessageResponse("Asesor activado."));
    }
}

using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Customers.Commands;
using Sales.Application.Customers.Dtos;
using Sales.Application.Customers.Queries;
using Sales.Application.Dtos;
using Sales.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Tags("Customers")]
[Authorize]
public sealed class CustomersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Customer", CustomerResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<CustomerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>> List(
        [FromQuery] GetCustomersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{customerId:guid}")]
    [AuthorizePermission("Customer", CustomerResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerResponse>> Get(Guid customerId, CancellationToken ct) =>
        Ok(await sender.Send(new GetCustomerByIdQuery(customerId), ct));

    [HttpPost]
    [AuthorizePermission("Customer", CustomerResource.Actions.Create)]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CreateCustomerRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateCustomerCommand(
                request.Kind,
                request.DisplayName,
                request.LanguageId,
                request.DocumentType,
                request.DocumentNumber,
                request.Phones,
                request.Emails,
                request.Addresses
            ),
            ct
        );
        return Created($"/api/customers/{response.Id}", response);
    }

    [HttpPut("{customerId:guid}")]
    [AuthorizePermission("Customer", CustomerResource.Actions.Update)]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid customerId,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateCustomerCommand(
                    customerId,
                    request.Kind,
                    request.DisplayName,
                    request.LanguageId,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.Phones,
                    request.Emails,
                    request.Addresses
                ),
                ct
            )
        );

    [HttpDelete("{customerId:guid}")]
    [AuthorizePermission("Customer", CustomerResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid customerId, CancellationToken ct)
    {
        await sender.Send(new DeleteCustomerCommand(customerId), ct);
        return Ok(new MessageResponse("Cliente eliminado."));
    }

    [HttpPut("{customerId:guid}/deactivate")]
    [AuthorizePermission("Customer", CustomerResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid customerId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateCustomerCommand(customerId), ct);
        return Ok(new MessageResponse("Cliente desactivado."));
    }

    [HttpPut("{customerId:guid}/activate")]
    [AuthorizePermission("Customer", CustomerResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid customerId, CancellationToken ct)
    {
        await sender.Send(new ActivateCustomerCommand(customerId), ct);
        return Ok(new MessageResponse("Cliente activado."));
    }
}

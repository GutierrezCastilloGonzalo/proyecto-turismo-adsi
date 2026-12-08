using Auth.Api.Authorization;
using EmailDelivery.Application.EmailDeliveries.Commands;
using EmailDelivery.Application.EmailDeliveries.Dtos;
using EmailDelivery.Application.EmailDeliveries.Queries;
using EmailDelivery.Domain.Authorization.Resources;
using EmailDelivery.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace EmailDelivery.Api.Controllers;

[ApiController]
[Route("api/email-deliveries")]
[Tags("Email Delivery")]
public sealed class EmailDeliveriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(PagedResponse<EmailDeliveryListItemResponse>),
        StatusCodes.Status200OK
    )]
    public Task<PagedResponse<EmailDeliveryListItemResponse>> GetAll(
        [FromQuery] GetEmailDeliveriesQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);

    [HttpGet("overview")]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(EmailDeliveryOverviewResponse), StatusCodes.Status200OK)]
    public Task<EmailDeliveryOverviewResponse> Overview(CancellationToken ct) =>
        sender.Send(new GetEmailDeliveryOverviewQuery(), ct);

    [HttpGet("inbox-summary")]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(EmailDeliveryInboxSummaryResponse), StatusCodes.Status200OK)]
    public Task<EmailDeliveryInboxSummaryResponse> InboxSummary(CancellationToken ct) =>
        sender.Send(new GetEmailDeliveryInboxSummaryQuery(), ct);

    [HttpGet("{id:guid}")]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(EmailDeliveryDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<EmailDeliveryDetailResponse>> Get(
        Guid id,
        [FromQuery] bool includePreview,
        CancellationToken ct
    )
    {
        if (includePreview)
            Response.Headers.CacheControl = "private, no-store";

        return Ok(await sender.Send(new GetEmailDeliveryQuery(id, includePreview), ct));
    }

    [HttpPost("{id:guid}/retry")]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.Retry)]
    [ProducesResponseType(typeof(EmailDeliveryDetailResponse), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<EmailDeliveryDetailResponse>> Retry(
        Guid id,
        CancellationToken ct
    )
    {
        var result = await sender.Send(new ScheduleManualEmailRetryCommand(id), ct);
        return AcceptedAtAction(nameof(Get), new { id }, result);
    }
}

[ApiController]
[Route("api/email-delivery-statuses")]
[Tags("Email Delivery")]
public sealed class EmailDeliveryStatusesController : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("EmailDelivery", EmailDeliveryResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<EmailDeliveryStatusInfo>),
        StatusCodes.Status200OK
    )]
    public ActionResult<IReadOnlyCollection<EmailDeliveryStatusInfo>> GetAll() =>
        Ok(EmailDeliveryStatusInfo.All);
}

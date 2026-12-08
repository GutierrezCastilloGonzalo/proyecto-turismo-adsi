using System.Security.Claims;
using Auth.Api.Authorization;
using Correspondence.Application.Threads.Commands;
using Correspondence.Application.Threads.Dtos;
using Correspondence.Application.Threads.Queries;
using Correspondence.Domain.Authorization.Resources;
using Correspondence.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Correspondence.Api.Controllers;

/// <summary>Conversaciones del buzón propio del asesor autenticado.</summary>
[ApiController]
[Route("api/correspondence/threads")]
[Tags("Correspondence")]
[Authorize]
public sealed class ThreadsController(ISender sender) : ControllerBase
{
    private bool TryGetAccountId(out Guid accountId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out accountId);
    }

    [HttpGet]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(PagedResponse<ThreadListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ThreadListItemResponse>>> GetAll(
        [FromQuery] EmailCategory category = EmailCategory.Primary,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await sender.Send(new GetThreadsQuery(accountId, category, page, pageSize), ct));
    }

    [HttpGet("{id:guid}/messages")]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(List<ThreadMessageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ThreadMessageResponse>>> GetMessages(
        Guid id,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(new GetThreadMessagesQuery(accountId, id), ct);
        await sender.Send(new MarkThreadReadCommand(accountId, id), ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/messages")]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(ThreadMessageResponse), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ThreadMessageResponse>> Reply(
        Guid id,
        [FromBody] SendThreadMessageRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new SendMessageCommand(
                accountId,
                id,
                ToAddress: null,
                request.Subject,
                request.BodyText
            ),
            ct
        );
        return AcceptedAtAction(nameof(GetMessages), new { id }, result);
    }

    [HttpPost]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(ThreadMessageResponse), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ThreadMessageResponse>> Start(
        [FromBody] StartThreadRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new SendMessageCommand(
                accountId,
                ThreadId: null,
                request.ToAddress,
                request.Subject,
                request.BodyText
            ),
            ct
        );
        return Accepted(result);
    }
}

public sealed record SendThreadMessageRequest(string Subject, string BodyText);

public sealed record StartThreadRequest(string ToAddress, string Subject, string BodyText);

using System.Security.Claims;
using Auth.Api.Authorization;
using Correspondence.Application.Mailbox.Commands;
using Correspondence.Application.Mailbox.Dtos;
using Correspondence.Application.Mailbox.Queries;
using Correspondence.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Correspondence.Api.Controllers;

/// <summary>Autoservicio: cada asesor gestiona únicamente el buzón vinculado a su propia cuenta.</summary>
[ApiController]
[Route("api/correspondence/mailbox")]
[Tags("Correspondence")]
[Authorize]
public sealed class MailboxController(ISender sender) : ControllerBase
{
    private bool TryGetAccountId(out Guid accountId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out accountId);
    }

    [HttpGet]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(MailboxResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MailboxResponse>> Get(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await sender.Send(new GetMailboxQuery(accountId), ct));
    }

    [HttpPut]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(typeof(MailboxResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MailboxResponse>> Configure(
        [FromBody] ConfigureMailboxRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new ConfigureMailboxCommand(accountId, request.EmailAddress, request.AppPassword),
            ct
        );
        return Ok(result);
    }

    [HttpDelete]
    [AuthorizePermission("Mailbox", MailboxResource.Actions.ManageOwn)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        await sender.Send(new DisconnectMailboxCommand(accountId), ct);
        return NoContent();
    }
}

public sealed record ConfigureMailboxRequest(string EmailAddress, string AppPassword);

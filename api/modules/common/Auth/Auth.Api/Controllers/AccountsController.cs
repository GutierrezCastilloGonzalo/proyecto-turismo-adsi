using Auth.Api.Authorization;
using Auth.Application.Accounts.Commands;
using Auth.Application.Accounts.Queries;
using Auth.Application.Dtos;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Tags("Accounts")]
[Authorize]
public sealed class AccountsController(
    ISender sender,
    IAccountRepository accountRepository,
    DbContext db
) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Account", "ViewResource")]
    [ProducesResponseType(typeof(PagedResponse<PanelUserListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PanelUserListItemDto>>> List(
        [FromQuery] ListPanelUsersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{accountId:guid}")]
    [AuthorizePermission("Account", "ViewResource")]
    [ProducesResponseType(typeof(PanelUserListItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PanelUserListItemDto>> Get(
        Guid accountId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetPanelUserQuery(accountId), ct));

    [HttpPost]
    [AuthorizePermission("Account", "Create")]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AccountResponse>> Create(
        [FromBody] CreatePanelUserRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateAccountCommand(
                request.Email,
                request.Password,
                request.RoleIds,
                request.FirstName,
                request.DocumentType,
                request.DocumentNumber,
                request.FirstLastName,
                request.SecondLastName
            ),
            ct
        );
        return Created($"/api/accounts/{response.Id}", response);
    }

    [HttpGet("{accountId:guid}/roles")]
    [AuthorizePermission("Account", "ViewResource")]
    [ProducesResponseType(typeof(AccountRolesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountRolesResponse>> GetRoles(
        Guid accountId,
        CancellationToken ct
    )
    {
        var account = await accountRepository.GetByIdAsync(accountId, ct);
        if (account is null)
            return NotFound();

        var assignedRoles = await db.Set<AccountRole>()
            .Where(ar => ar.AccountId == accountId)
            .Join(
                db.Set<AppRole>().Where(r => r.IsActive),
                ar => ar.RoleId,
                r => r.Id,
                (ar, r) =>
                    new RoleDto(
                        r.Id,
                        r.Name,
                        r.Description,
                        r.IsActive,
                        r.CreatedAt,
                        r.UpdatedAt,
                        r.DeletedAt,
                        r.CreatedBy,
                        null
                    )
            )
            .ToListAsync(ct);

        return Ok(new AccountRolesResponse(assignedRoles, Array.Empty<Guid>()));
    }

    [HttpPut("{accountId:guid}/roles")]
    [AuthorizePermission("Account", "Update")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> SetRoles(
        Guid accountId,
        [FromBody] SetUserRolesRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(
            new SetAccountRolesCommand(accountId, request.RoleIds, request.GrantedBranchIds),
            ct
        );
        return Ok(new MessageResponse("Roles actualizados exitosamente."));
    }

    [HttpPut("{accountId:guid}/email")]
    [AuthorizePermission("Account", "Update")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> ChangeEmail(
        Guid accountId,
        [FromBody] ChangeAccountEmailRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new ChangeAccountEmailCommand(accountId, request.Email), ct);
        return Ok(new MessageResponse("Email actualizado exitosamente."));
    }

    [HttpPut("{accountId:guid}/password")]
    [AuthorizePermission("Account", "Update")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> SetPassword(
        Guid accountId,
        [FromBody] SetAccountPasswordRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new SetAccountPasswordCommand(accountId, request.Password), ct);
        return Ok(new MessageResponse("Contraseña actualizada exitosamente."));
    }

    [HttpPut("{accountId:guid}/deactivate")]
    [AuthorizePermission("Account", "Archive")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid accountId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateAccountCommand(accountId), ct);
        return Ok(new MessageResponse("Cuenta desactivada."));
    }

    [HttpPut("{accountId:guid}/activate")]
    [AuthorizePermission("Account", "Archive")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid accountId, CancellationToken ct)
    {
        await sender.Send(new ActivateAccountCommand(accountId), ct);
        return Ok(new MessageResponse("Cuenta activada."));
    }
}

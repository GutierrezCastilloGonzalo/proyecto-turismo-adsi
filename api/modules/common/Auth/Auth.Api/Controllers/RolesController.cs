using System.Security.Claims;
using Auth.Api.Authorization;
using Auth.Application.Dtos;
using Auth.Application.Roles.Commands;
using Auth.Application.Roles.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Tags("Roles")]
[Authorize]
public sealed class RolesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [AuthorizePermission("Role", "Create")]
    [ProducesResponseType(typeof(CreateRoleResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CreateRoleResponse>> Create(
        [FromBody] CreateRoleRequest request,
        CancellationToken ct
    )
    {
        var roleId = await sender.Send(
            new CreateRoleCommand(
                request.Name,
                request.Description,
                request.Permissions,
                GetUserId()
            ),
            ct
        );
        return Ok(new CreateRoleResponse(roleId));
    }

    [HttpGet]
    [AuthorizePermission("Role", "ViewResource")]
    [ProducesResponseType(typeof(PagedResponse<RoleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<RoleDto>>> List(
        [FromQuery] GetRolesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{roleId:guid}")]
    [AuthorizePermission("Role", "ViewResource")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDto>> Get(Guid roleId, CancellationToken ct) =>
        Ok(await sender.Send(new GetRoleQuery(roleId), ct));

    [HttpPut("{roleId:guid}")]
    [AuthorizePermission("Role", "Update")]
    [ProducesResponseType(typeof(RoleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDto>> Update(
        Guid roleId,
        [FromBody] UpdateRoleRequest request,
        CancellationToken ct
    )
    {
        var result = await sender.Send(
            new UpdateRoleCommand(roleId, request.Name, request.Description, request.Permissions),
            ct
        );
        return Ok(result);
    }

    [HttpDelete("{roleId:guid}")]
    [AuthorizePermission("Role", "Delete")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid roleId, CancellationToken ct)
    {
        await sender.Send(new DeleteRoleCommand(roleId), ct);
        return Ok(new MessageResponse("Rol eliminado."));
    }

    [HttpPut("{roleId:guid}/deactivate")]
    [AuthorizePermission("Role", "Archive")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(Guid roleId, CancellationToken ct)
    {
        await sender.Send(new DeactivateRoleCommand(roleId), ct);
        return Ok(new MessageResponse("Rol desactivado."));
    }

    [HttpPut("{roleId:guid}/activate")]
    [AuthorizePermission("Role", "Archive")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid roleId, CancellationToken ct)
    {
        await sender.Send(new ActivateRoleCommand(roleId), ct);
        return Ok(new MessageResponse("Rol activado."));
    }

    private Guid? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}

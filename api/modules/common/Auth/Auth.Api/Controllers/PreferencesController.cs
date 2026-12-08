using System.Security.Claims;
using Auth.Application.Dtos;
using Auth.Application.Preferences.Commands;
using Auth.Application.Preferences.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth/preferences")]
[Tags("Auth Preferences")]
[Authorize]
public sealed class PreferencesController(ISender sender) : ControllerBase
{
    private bool TryGetAccountId(out Guid accountId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out accountId);
    }

    [HttpGet]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> GetPreferences(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(new GetAccountPreferencesQuery(accountId), ct);
        return Ok(result);
    }

    [HttpPut("launcher-order")]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> UpdateLauncherOrder(
        [FromBody] UpdateLauncherAppOrderRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new UpdateLauncherAppOrderCommand(accountId, request.LauncherAppOrder),
            ct
        );
        return Ok(result);
    }

    [HttpPut("dock-pins")]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> UpdatePinnedDockApps(
        [FromBody] UpdatePinnedDockAppsRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new UpdatePinnedDockAppsCommand(accountId, request.PinnedDockAppIds),
            ct
        );
        return Ok(result);
    }

    [HttpPut("theme")]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> UpdateTheme(
        [FromBody] UpdateThemeRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(new UpdateThemeCommand(accountId, request.Theme), ct);
        return Ok(result);
    }

    [HttpPut("dock-visibility")]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> UpdateDockVisibility(
        [FromBody] UpdateDockVisibilityRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new UpdateDockVisibilityCommand(accountId, request.IsDockVisible),
            ct
        );
        return Ok(result);
    }

    [HttpPut("dock-transparency")]
    [ProducesResponseType(typeof(AccountPreferencesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountPreferencesResponse>> UpdateDockTransparency(
        [FromBody] UpdateDockTransparencyRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await sender.Send(
            new UpdateDockTransparencyCommand(accountId, request.DockTransparency),
            ct
        );
        return Ok(result);
    }
}

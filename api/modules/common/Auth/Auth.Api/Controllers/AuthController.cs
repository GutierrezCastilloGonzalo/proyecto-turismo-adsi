using System.Security.Claims;
using Auth.Application.Auth.Commands;
using Auth.Application.Auth.Queries;
using Auth.Application.Dtos;
using Auth.Application.Options;
using Auth.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(ISender sender, IOptions<AuthCookieOptions> cookieOptions)
    : ControllerBase
{
    private AuthCookieOptions CookieOpts => cookieOptions.Value;

    private SameSiteMode ResolveSameSite() =>
        Enum.TryParse<SameSiteMode>(CookieOpts.SameSite, true, out var mode)
            ? mode
            : SameSiteMode.Lax;

    private CookieOptions BuildAppendOptions(DateTimeOffset? expires) =>
        new()
        {
            HttpOnly = true,
            Secure = CookieOpts.Secure,
            SameSite = ResolveSameSite(),
            Expires = expires,
            IsEssential = true,
            Domain = string.IsNullOrWhiteSpace(CookieOpts.Domain) ? null : CookieOpts.Domain,
        };

    private CookieOptions BuildDeleteOptions() =>
        new()
        {
            HttpOnly = true,
            Secure = CookieOpts.Secure,
            SameSite = ResolveSameSite(),
            Domain = string.IsNullOrWhiteSpace(CookieOpts.Domain) ? null : CookieOpts.Domain,
            Expires = DateTimeOffset.UnixEpoch,
        };

    private void AppendSessionCookie(Guid sessionId, bool remember, DateTimeOffset expiresAt) =>
        Response.Cookies.Append(
            CookieOpts.Name,
            sessionId.ToString(),
            BuildAppendOptions(remember ? expiresAt : null)
        );

    private void ClearSessionCookie() =>
        Response.Cookies.Append(CookieOpts.Name, string.Empty, BuildDeleteOptions());

    private bool TryGetAccountId(out Guid accountId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out accountId);
    }

    private bool TryGetSessionId(out Guid sessionId)
    {
        var value = User.FindFirstValue("session_id");
        return Guid.TryParse(value, out sessionId);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct
    )
    {
        var lifetime = CookieOpts.LifetimeFor(request.Remember);
        var result = await sender.Send(
            new LoginCommand(
                request.Email,
                request.Password,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                Request.Headers.UserAgent.ToString(),
                request.Remember,
                lifetime,
                request.ClientKind
            ),
            ct
        );

        if (request.ClientKind == AuthClientKind.Browser)
        {
            if (result.SessionId is not { } browserSessionId)
                throw new InvalidOperationException("Login Browser sin SessionId interno.");

            AppendSessionCookie(browserSessionId, request.Remember, result.ExpiresAt);
            return Ok(result with { SessionId = null });
        }

        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoginResponse>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken ct
    )
    {
        var result = await sender.Send(new RefreshApiTokenCommand(request.RefreshToken), ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId) || !TryGetSessionId(out var sessionId))
            return Unauthorized();

        await sender.Send(new LogoutCommand(accountId, sessionId), ct);
        ClearSessionCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AccountProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountProfileResponse>> GetMe(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(await sender.Send(new GetAccountProfileQuery(accountId), ct));
    }

    [HttpPut("profile")]
    [Authorize]
    [ProducesResponseType(typeof(AccountProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountProfileResponse>> CompleteProfile(
        [FromBody] CompleteProfileRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        return Ok(
            await sender.Send(
                new CompleteAccountProfileCommand(
                    accountId,
                    request.FirstName,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.FirstLastName,
                    request.SecondLastName
                ),
                ct
            )
        );
    }

    [HttpPost("request-password-reset")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-password-reset")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> RequestPasswordReset(
        [FromBody] RequestPasswordResetRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new RequestPasswordResetCommand(request.Email), ct);
        return Ok(
            new MessageResponse(
                "Si la cuenta existe, se ha enviado un enlace para restablecer la contraseña."
            )
        );
    }

    [HttpGet("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ValidateResetTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ValidateResetTokenResponse>> ValidateResetToken(
        [FromQuery] string email,
        [FromQuery] string token,
        CancellationToken ct
    )
    {
        var isValid = await sender.Send(new ValidateResetTokenQuery(email, token), ct);
        return Ok(new ValidateResetTokenResponse(isValid));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(
            new ResetPasswordCommand(request.Email, request.Token, request.NewPassword),
            ct
        );
        return Ok(new MessageResponse("Contraseña restablecida exitosamente."));
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MessageResponse>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        TryGetSessionId(out var sessionId);
        await sender.Send(
            new ChangePasswordCommand(
                accountId,
                sessionId == default ? null : sessionId,
                request.CurrentPassword,
                request.NewPassword
            ),
            ct
        );
        return Ok(new MessageResponse("Contraseña actualizada exitosamente."));
    }

    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<SessionListItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SessionListItem>>> ListSessions(
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        TryGetSessionId(out var currentSessionId);
        return Ok(
            await sender.Send(
                new ListSessionsQuery(
                    accountId,
                    currentSessionId == default ? null : currentSessionId
                ),
                ct
            )
        );
    }

    [HttpDelete("sessions/{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        await sender.Send(new RevokeSessionCommand(accountId, id), ct);

        if (TryGetSessionId(out var current) && current == id)
            ClearSessionCookie();

        return NoContent();
    }

    [HttpDelete("sessions/others")]
    [Authorize]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> RevokeOtherSessions(CancellationToken ct)
    {
        if (!TryGetAccountId(out var accountId) || !TryGetSessionId(out var sessionId))
            return Unauthorized();

        var count = await sender.Send(new RevokeOtherSessionsCommand(accountId, sessionId), ct);
        return Ok(count);
    }

    [HttpPost("close-account")]
    [Authorize]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MessageResponse>> CloseAccount(
        [FromBody] CloseAccountRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        await sender.Send(new CloseAccountCommand(accountId, request.Password), ct);
        ClearSessionCookie();
        return Ok(new MessageResponse("Cuenta cerrada exitosamente."));
    }
}

public sealed record LoginRequest(
    string Email,
    string Password,
    bool Remember = false,
    AuthClientKind ClientKind = AuthClientKind.Browser
);

public sealed record RefreshRequest(string RefreshToken);

public sealed record RequestPasswordResetRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record CloseAccountRequest(string Password);

public sealed record ValidateResetTokenResponse(bool Valid);

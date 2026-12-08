using System.Security.Claims;
using System.Text.Encodings.Web;
using Auth.Application.Options;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Auth.Infrastructure.Authentication;

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    DbContext db,
    IUserPermissionRepository userPermissions,
    IApiTokenService apiTokens,
    IOptions<AuthCookieOptions> cookieOptions,
    IOptions<AuthOptions> authOptions
) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string PermissionsItemKey = "permissions";

    private AuthCookieOptions CookieOpts => cookieOptions.Value;
    private AuthOptions AuthOpts => authOptions.Value;

    private SameSiteMode ResolveSameSite() =>
        Enum.TryParse<SameSiteMode>(CookieOpts.SameSite, true, out var mode)
            ? mode
            : SameSiteMode.Lax;

    public CookieOptions BuildAppendOptions(DateTimeOffset? expires) =>
        new()
        {
            HttpOnly = true,
            Secure = CookieOpts.Secure,
            SameSite = ResolveSameSite(),
            Expires = expires,
            IsEssential = true,
            Domain = string.IsNullOrWhiteSpace(CookieOpts.Domain) ? null : CookieOpts.Domain,
        };

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var resolve = await TryResolveSessionAsync();
        if (!resolve.Ok)
            return AuthenticateResult.NoResult();

        var sessionId = resolve.SessionId;

        var session = await db.Set<Session>()
            .FirstOrDefaultAsync(s => s.Id == sessionId, Context.RequestAborted);

        if (session is null || !session.IsUsable)
            return AuthenticateResult.Fail("Sesión inválida o expirada.");

        var account = await db.Set<Account>()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == session.AccountId, Context.RequestAborted);

        if (account is null || !account.IsActive)
            return AuthenticateResult.Fail("Cuenta inválida o desactivada.");

        var sliding = CookieOpts.LifetimeFor(session.IsPersistent);
        if (session.ShouldRefresh(sliding))
        {
            session.Refresh(sliding, CookieOpts.AbsoluteSessionLength);
            await db.SaveChangesAsync(Context.RequestAborted);
            Response.Cookies.Append(
                CookieOpts.Name,
                session.Id.ToString(),
                BuildAppendOptions(session.IsPersistent ? session.ExpiresAt : null)
            );
        }

        var permissionKeys = await userPermissions.GetPermissionKeysAsync(
            account.Id,
            Context.RequestAborted
        );
        Context.Items[PermissionsItemKey] = permissionKeys.ToHashSet(StringComparer.Ordinal);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Email, account.Email),
            new("session_id", session.Id.ToString()),
        };

        if (account.PersonId is { } personId)
        {
            var row = await db.Set<People.Domain.Entities.NaturalPerson>()
                .AsNoTracking()
                .Where(p => p.Id == personId)
                .Select(p => new
                {
                    p.FirstName,
                    p.FirstLastName,
                    p.SecondLastName,
                })
                .FirstOrDefaultAsync(Context.RequestAborted);
            if (row is not null)
            {
                var fullName = string.Join(
                    ' ',
                    new[] { row.FirstName, row.FirstLastName, row.SecondLastName }.Where(x =>
                        !string.IsNullOrWhiteSpace(x)
                    )
                );
                if (!string.IsNullOrWhiteSpace(fullName))
                    claims.Add(new Claim(ClaimTypes.Name, fullName));
            }
        }

        foreach (
            var role in await userPermissions.GetRoleNamesAsync(account.Id, Context.RequestAborted)
        )
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private async Task<(bool Ok, Guid SessionId)> TryResolveSessionAsync()
    {
        if (
            Request.Cookies.TryGetValue(CookieOpts.Name, out var cookieValue)
            && Guid.TryParse(cookieValue, out var cookieSessionId)
        )
            return (true, cookieSessionId);

        if (
            Request.Headers.TryGetValue("Authorization", out var header)
            && header.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        )
        {
            var token = header.ToString()["Bearer ".Length..].Trim();

            var resolved = await apiTokens.TryResolveAccessAsync(token, Context.RequestAborted);
            if (resolved is { } pair)
                return (true, pair.SessionId);

            if (AuthOpts.AllowLegacySessionBearer && Guid.TryParse(token, out var legacySessionId))
            {
                Logger.LogWarning("Legacy session Bearer usado (GUID).");
                return (true, legacySessionId);
            }
        }

        return (false, default);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/problem+json";
        return Response.WriteAsJsonAsync(
            new
            {
                status = 401,
                title = "No autenticado",
                detail = "Debes iniciar sesión para continuar.",
            }
        );
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/problem+json";
        return Response.WriteAsJsonAsync(
            new
            {
                status = 403,
                title = "Acceso denegado",
                detail = "No tienes permiso para esta operación.",
            }
        );
    }
}

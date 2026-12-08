using System.Security.Cryptography;
using System.Text;
using Auth.Application.Options;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Setup.Application.Common;

namespace Auth.Infrastructure.Services;

public sealed class ApiTokenService(DbContext db, IUnitOfWork uow, IOptions<AuthOptions> options)
    : IApiTokenService
{
    public Task<IssuedApiTokenPair> IssuePairAsync(
        Guid accountId,
        Guid sessionId,
        CancellationToken ct = default
    )
    {
        var opts = options.Value;
        var accessPlain = CreateOpaqueToken();
        var refreshPlain = CreateOpaqueToken();
        var accessExp = DateTimeOffset.UtcNow.AddMinutes(opts.AccessTokenLifetimeMinutes);
        var refreshExp = DateTimeOffset.UtcNow.AddDays(opts.RefreshTokenLifetimeDays);

        uow.Add(
            new ApiToken(accountId, sessionId, ApiTokenKind.Access, Hash(accessPlain), accessExp)
        );
        uow.Add(
            new ApiToken(accountId, sessionId, ApiTokenKind.Refresh, Hash(refreshPlain), refreshExp)
        );

        return Task.FromResult(
            new IssuedApiTokenPair(accessPlain, refreshPlain, accessExp, refreshExp)
        );
    }

    public async Task<(Guid AccountId, Guid SessionId)?> TryResolveAccessAsync(
        string accessToken,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return null;

        var hash = Hash(accessToken);
        var token = await db.Set<ApiToken>()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t =>
                    t.Kind == ApiTokenKind.Access
                    && t.TokenHash == hash
                    && t.RevokedAt == null
                    && t.ExpiresAt > DateTimeOffset.UtcNow
                    && t.IsActive,
                ct
            );

        return token is null ? null : (token.AccountId, token.SessionId);
    }

    public async Task<RefreshedApiSession?> TryRefreshAsync(
        string refreshToken,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var hash = Hash(refreshToken);
        var token = await db.Set<ApiToken>()
            .FirstOrDefaultAsync(
                t =>
                    t.Kind == ApiTokenKind.Refresh
                    && t.TokenHash == hash
                    && t.RevokedAt == null
                    && t.ExpiresAt > DateTimeOffset.UtcNow
                    && t.IsActive,
                ct
            );

        if (token is null)
            return null;

        var session = await db.Set<Session>().FirstOrDefaultAsync(s => s.Id == token.SessionId, ct);
        if (session is null || !session.IsUsable)
            return null;

        token.Revoke();

        var accessTokens = await db.Set<ApiToken>()
            .Where(t =>
                t.SessionId == token.SessionId
                && t.Kind == ApiTokenKind.Access
                && t.RevokedAt == null
            )
            .ToListAsync(ct);
        foreach (var a in accessTokens)
            a.Revoke();

        var pair = await IssuePairAsync(token.AccountId, token.SessionId, ct);
        return new RefreshedApiSession(pair, token.AccountId, token.SessionId);
    }

    public async Task RevokeBySessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        var tokens = await db.Set<ApiToken>()
            .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var t in tokens)
            t.Revoke();
    }

    public async Task RevokeByAccountAsync(Guid accountId, CancellationToken ct = default)
    {
        var tokens = await db.Set<ApiToken>()
            .Where(t => t.AccountId == accountId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var t in tokens)
            t.Revoke();
    }

    private static string CreateOpaqueToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string Hash(string plain)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(plain));
        return Convert.ToHexString(hash);
    }
}

using Auth.Domain.Entities;

namespace Auth.Application.Services;

public interface IPasswordHasher
{
    string Hash(Account account, string password);
    bool Verify(Account account, string password);
}

public sealed record IssuedApiTokenPair(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessExpiresAt,
    DateTimeOffset RefreshExpiresAt
);

public sealed record RefreshedApiSession(IssuedApiTokenPair Tokens, Guid AccountId, Guid SessionId);

public interface IApiTokenService
{
    Task<IssuedApiTokenPair> IssuePairAsync(
        Guid accountId,
        Guid sessionId,
        CancellationToken ct = default
    );

    Task<(Guid AccountId, Guid SessionId)?> TryResolveAccessAsync(
        string accessToken,
        CancellationToken ct = default
    );

    Task<RefreshedApiSession?> TryRefreshAsync(string refreshToken, CancellationToken ct = default);

    Task RevokeBySessionAsync(Guid sessionId, CancellationToken ct = default);
    Task RevokeByAccountAsync(Guid accountId, CancellationToken ct = default);
}

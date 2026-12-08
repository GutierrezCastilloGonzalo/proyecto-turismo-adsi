using Setup.Domain.Context;

namespace Setup.Domain.ValueObjects;

/// <summary>
/// Denormalized snapshot of the user who performed an action. Stored as jsonb
/// so the record remains self-contained even if the account is later modified or deleted.
/// </summary>
public sealed record ActorSnapshot(
    Guid AccountId,
    string Email,
    string? FullName,
    string? Alias,
    string? OrgArea = null
)
{
    public string DisplayName => FullName ?? Email;

    public static ActorSnapshot? From(ICurrentUserContext ctx) =>
        ctx is { IsAuthenticated: true, AccountId: { } accountId }
            ? new ActorSnapshot(accountId, ctx.Email ?? "", ctx.FullName, ctx.Alias)
            : null;
}

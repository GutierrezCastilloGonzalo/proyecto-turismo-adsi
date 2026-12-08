using Setup.Domain.Context;

namespace Setup.Infrastructure.Context;

public sealed class CurrentUserContext : ICurrentUserContext
{
    public bool IsAuthenticated => AccountId.HasValue;
    public Guid? AccountId { get; set; }
    public string? FullName { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Email { get; set; }
    public string? Alias { get; set; }
    public IReadOnlyCollection<string> Roles { get; set; } = [];

    public void Populate(
        Guid accountId,
        string? email,
        IReadOnlyCollection<string> roles,
        string? fullName = null,
        string? alias = null,
        string? avatarUrl = null
    )
    {
        AccountId = accountId;
        Email = email;
        Roles = roles ?? [];
        FullName = fullName ?? email;
        Alias = alias ?? email;
        AvatarUrl = avatarUrl;
    }
}

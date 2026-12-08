using Auth.Domain.Entities;

namespace Auth.Application.Dtos;

public static class AccountResponseMapper
{
    public static AccountResponse ToResponse(this Account account, string? displayName = null) =>
        new(
            account.Id,
            account.Email,
            account.PersonId,
            displayName,
            account.IsActive,
            account.MustChangePassword,
            account.CreatedAt
        );

    public static PanelUserListItemDto ToPanelUserListItem(
        this Account account,
        IReadOnlyList<string> roles,
        string? displayName = null
    ) =>
        new(
            account.Id,
            account.Email,
            account.PersonId,
            displayName,
            account.IsActive,
            account.IsSystemSeed,
            account.MustChangePassword,
            account.CreatedAt,
            roles
        );

    public static AccountProfileResponse ToProfileResponse(
        this Account account,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions,
        NaturalPersonProfileDto? person = null
    ) =>
        new(
            account.Id,
            account.Email,
            account.MustChangePassword,
            account.IsSystemSeed,
            roles,
            permissions,
            account.PersonId,
            person
        );
}

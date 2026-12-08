namespace Setup.Domain.Context;

/// <summary>
/// Contexto ambiental por request sobre el usuario autenticado.
/// </summary>
public interface ICurrentUserContext
{
    bool IsAuthenticated { get; }
    Guid? AccountId { get; }
    string? FullName { get; }
    string? AvatarUrl { get; }
    string? Email { get; }
    string? Alias { get; }
    IReadOnlyCollection<string> Roles { get; }
}

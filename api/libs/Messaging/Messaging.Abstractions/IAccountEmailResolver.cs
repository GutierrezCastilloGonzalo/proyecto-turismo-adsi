namespace Messaging.Abstractions;

/// <summary>
/// Resolves account IDs to email addresses. Implemented in the Auth module.
/// Used by <c>EmailChannelStrategy</c> to send email notifications.
/// </summary>
public interface IAccountEmailResolver
{
    Task<IReadOnlyList<string>> ResolveEmailsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken ct = default
    );
}

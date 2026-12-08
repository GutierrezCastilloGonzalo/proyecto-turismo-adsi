using Messaging.Abstractions;
using Notifications.Domain.Entities;
using Notifications.Domain.Repositories;
using Setup.Application.Common;

namespace Notifications.Infrastructure;

/// <summary>
/// Persists notifications via the standard IUnitOfWork pattern.
/// Safe to use from PostCommitTransactionInterceptor because the interceptor
/// dispatches events in a new DI scope with a clean DbContext.
/// </summary>
public sealed class PersistentNotificationSink(INotificationRepository repo, IUnitOfWork uow)
    : IPersistentNotificationSink
{
    public async Task<IReadOnlyList<Guid>> PersistAsync(
        IReadOnlyList<PersistentNotificationEntry> entries,
        CancellationToken ct = default
    )
    {
        var accountIds = new List<Guid>();

        foreach (var entry in entries)
        {
            repo.Add(
                new Notification(
                    entry.AccountId,
                    entry.Content,
                    entry.Severity,
                    entry.Action,
                    entry.Type,
                    entry.Priority,
                    entry.Category,
                    entry.Title,
                    entry.Actor,
                    entry.ExpiresAt
                )
            );
            accountIds.Add(entry.AccountId);
        }

        await uow.SaveChangesAsync(ct);
        return accountIds.Distinct().ToList();
    }
}

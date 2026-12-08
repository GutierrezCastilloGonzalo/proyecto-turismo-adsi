using Notifications.Domain.Entities;
using Setup.Domain.Pagination;
using Setup.Domain.Repositories;

namespace Notifications.Domain.Repositories;

public interface INotificationRepository : IRepository<Notification>
{
    Task<PagedResponse<TResult>> FindPagedAsync<TResult>(
        PagedRequest request,
        Func<IQueryable<Notification>, IQueryable<Notification>> filter,
        Func<Notification, TResult> mapper,
        CancellationToken ct = default
    );

    Task<List<Notification>> FindUnreadByAccountAsync(
        Guid accountId,
        CancellationToken ct = default
    );
}

using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Entities;
using Notifications.Domain.Repositories;
using Setup.Application.Pagination;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Notifications.Infrastructure.Repositories;

public class NotificationRepository(DbContext context)
    : Repository<Notification>(context),
        INotificationRepository
{
    public Task<PagedResponse<TResult>> FindPagedAsync<TResult>(
        PagedRequest request,
        Func<IQueryable<Notification>, IQueryable<Notification>> filter,
        Func<Notification, TResult> mapper,
        CancellationToken ct = default
    )
    {
        var query = filter(Query());

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.ToLower();
            query = query.Where(n => n.Title != null && n.Title.ToLower().Contains(search));
        }

        return query.OrderByDescending(n => n.CreatedAt).ToPagedResponseAsync(request, mapper, ct);
    }

    public Task<List<Notification>> FindUnreadByAccountAsync(
        Guid accountId,
        CancellationToken ct = default
    ) => Query().Where(n => n.AccountId == accountId && !n.IsRead).ToListAsync(ct);
}

using MediatR;
using Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Context;

namespace Notifications.Application.Queries.GetCounts;

public sealed class GetNotificationCountsHandler(
    INotificationRepository repo,
    ICurrentUserContext userContext
) : IRequestHandler<GetNotificationCountsQuery, NotificationCountsResponse>
{
    public async Task<NotificationCountsResponse> Handle(
        GetNotificationCountsQuery request,
        CancellationToken ct
    )
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        var query = repo.Query().Where(n => n.AccountId == accountId);

        var counts = await query
            .GroupBy(_ => 1)
            .Select(g => new NotificationCountsResponse(
                g.Count(),
                g.Count(n => !n.IsRead),
                g.Count(n => n.Type == NotificationType.Mention),
                g.Count(n => n.Type == NotificationType.Approval)
            ))
            .FirstOrDefaultAsync(ct);

        return counts ?? new NotificationCountsResponse(0, 0, 0, 0);
    }
}

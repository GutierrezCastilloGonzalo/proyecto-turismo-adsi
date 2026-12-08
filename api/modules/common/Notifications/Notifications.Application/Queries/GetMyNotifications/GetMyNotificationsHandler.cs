using MediatR;
using Messaging.Abstractions;
using Notifications.Application.Dtos;
using Notifications.Domain;
using Notifications.Domain.Repositories;
using Setup.Domain.Context;
using Setup.Domain.Pagination;

namespace Notifications.Application.Queries.GetMyNotifications;

public sealed class GetMyNotificationsHandler(
    INotificationRepository repo,
    ICurrentUserContext userContext
) : IRequestHandler<GetMyNotificationsQuery, PagedResponse<NotificationResponse>>
{
    public Task<PagedResponse<NotificationResponse>> Handle(
        GetMyNotificationsQuery request,
        CancellationToken ct
    )
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        return repo.FindPagedAsync(
            request,
            q =>
            {
                q = q.Where(n => n.AccountId == accountId);

                if (request.Category is { } category)
                    q = q.Where(n => n.Category == category);

                if (request.Priority is { } priority)
                    q = q.Where(n => n.Priority == priority);

                if (request.Type is { } type)
                    q = q.Where(n => n.Type == type);

                if (request.IsRead is { } isRead)
                    q = q.Where(n => n.IsRead == isRead);

                if (!string.IsNullOrWhiteSpace(request.Search))
                {
                    var term = request.Search.Trim();
                    q = q.Where(n =>
                        (n.Title != null && n.Title.Contains(term))
                        || (n.Category != null && n.Category.Contains(term))
                    );
                }

                return q;
            },
            n => new NotificationResponse(
                n.Id,
                n.Content,
                n.Severity,
                n.Action,
                NotificationTypeInfo.From(n.Type),
                NotificationPriorityInfo.From(n.Priority),
                NotificationCategories.FromCode(n.Category),
                n.Title,
                n.Actor,
                n.IsRead,
                n.CreatedAt
            ),
            ct
        );
    }
}

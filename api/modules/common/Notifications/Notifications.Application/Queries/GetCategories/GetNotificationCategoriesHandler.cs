using MediatR;
using Messaging.Abstractions;
using Notifications.Domain;

namespace Notifications.Application.Queries.GetCategories;

public sealed class GetNotificationCategoriesHandler
    : IRequestHandler<GetNotificationCategoriesQuery, IReadOnlyCollection<NotificationCategory>>
{
    public Task<IReadOnlyCollection<NotificationCategory>> Handle(
        GetNotificationCategoriesQuery request,
        CancellationToken ct
    ) => Task.FromResult(NotificationCategories.All);
}

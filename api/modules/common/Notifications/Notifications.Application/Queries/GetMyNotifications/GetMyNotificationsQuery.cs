using MediatR;
using Messaging.Abstractions;
using Setup.Domain.Pagination;

namespace Notifications.Application.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQuery
    : PagedRequest,
        IRequest<PagedResponse<Dtos.NotificationResponse>>
{
    public string? Category { get; set; }
    public NotificationPriority? Priority { get; set; }
    public NotificationType? Type { get; set; }
    public bool? IsRead { get; set; }
}

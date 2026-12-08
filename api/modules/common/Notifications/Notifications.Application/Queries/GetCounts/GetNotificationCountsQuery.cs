using MediatR;

namespace Notifications.Application.Queries.GetCounts;

public sealed record GetNotificationCountsQuery : IRequest<NotificationCountsResponse>;

public sealed record NotificationCountsResponse(int Total, int Unread, int Mentions, int Approvals);

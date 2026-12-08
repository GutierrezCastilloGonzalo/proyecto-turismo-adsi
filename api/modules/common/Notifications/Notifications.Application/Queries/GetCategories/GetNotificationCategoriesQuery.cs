using MediatR;
using Messaging.Abstractions;

namespace Notifications.Application.Queries.GetCategories;

public sealed record GetNotificationCategoriesQuery
    : IRequest<IReadOnlyCollection<NotificationCategory>>;

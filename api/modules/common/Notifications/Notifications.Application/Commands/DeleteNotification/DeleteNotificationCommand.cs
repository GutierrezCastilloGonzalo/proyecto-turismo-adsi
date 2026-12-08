using MediatR;

namespace Notifications.Application.Commands.DeleteNotification;

public sealed record DeleteNotificationCommand(Guid NotificationId) : IRequest;

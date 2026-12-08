using MediatR;

namespace Notifications.Application.Commands.MarkAsRead;

public sealed record MarkAsReadCommand(IReadOnlyList<Guid> NotificationIds) : IRequest;

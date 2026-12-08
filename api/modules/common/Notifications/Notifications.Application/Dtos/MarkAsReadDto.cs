namespace Notifications.Application.Dtos;

public sealed record MarkAsReadDto(IReadOnlyList<Guid> NotificationIds);

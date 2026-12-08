using Messaging.Abstractions;
using Setup.Domain.Actions;
using Setup.Domain.ValueObjects;

namespace Notifications.Application.Dtos;

public sealed record NotificationResponse(
    Guid Id,
    MessageContent Content,
    string Severity,
    ClientUserAction? Action,
    NotificationTypeInfo Type,
    NotificationPriorityInfo Priority,
    NotificationCategory? Category,
    string? Title,
    ActorSnapshot? Actor,
    bool IsRead,
    DateTimeOffset CreatedAt
);

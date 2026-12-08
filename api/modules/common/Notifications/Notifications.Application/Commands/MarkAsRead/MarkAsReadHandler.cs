using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Context;

namespace Notifications.Application.Commands.MarkAsRead;

public sealed class MarkAsReadHandler(
    INotificationRepository repo,
    IUnitOfWork uow,
    ICurrentUserContext userContext,
    IValidator<MarkAsReadCommand> validator
) : CommandHandler<MarkAsReadCommand>(uow, validator)
{
    protected override async Task Execute(MarkAsReadCommand request, CancellationToken ct)
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        var notifications = await repo.Query()
            .Where(n =>
                request.NotificationIds.Contains(n.Id) && n.AccountId == accountId && !n.IsRead
            )
            .ToListAsync(ct);

        foreach (var notification in notifications)
            notification.MarkAsRead();
    }
}

using MediatR;
using Notifications.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Context;

namespace Notifications.Application.Commands.MarkAllAsRead;

public sealed class MarkAllAsReadHandler(
    INotificationRepository repo,
    IUnitOfWork uow,
    ICurrentUserContext userContext
) : IRequestHandler<MarkAllAsReadCommand>
{
    public async Task Handle(MarkAllAsReadCommand request, CancellationToken ct)
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        var unread = await repo.FindUnreadByAccountAsync(accountId, ct);

        foreach (var notification in unread)
            notification.MarkAsRead();

        await uow.SaveChangesAsync(ct);
    }
}

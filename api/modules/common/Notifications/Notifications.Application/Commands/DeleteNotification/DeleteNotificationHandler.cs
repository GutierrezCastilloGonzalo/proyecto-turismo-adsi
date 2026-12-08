using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;

namespace Notifications.Application.Commands.DeleteNotification;

public sealed class DeleteNotificationValidator : AbstractValidator<DeleteNotificationCommand>
{
    public DeleteNotificationValidator()
    {
        RuleFor(x => x.NotificationId).NotEmpty();
    }
}

public sealed class DeleteNotificationHandler(
    INotificationRepository repo,
    IUnitOfWork uow,
    ICurrentUserContext userContext,
    IValidator<DeleteNotificationCommand> validator
) : CommandHandler<DeleteNotificationCommand>(uow, validator)
{
    protected override async Task Execute(DeleteNotificationCommand request, CancellationToken ct)
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        var notification =
            await repo.Query().FirstOrDefaultAsync(n => n.Id == request.NotificationId, ct)
            ?? throw new NotFoundException("Notification", request.NotificationId.ToString());

        DomainException.ThrowIf(
            notification.AccountId != accountId,
            "No tienes permiso para eliminar esta notificación."
        );

        repo.Remove(notification);
    }
}

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Entities;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Context;

namespace Notifications.Application.Commands.SubscribePush;

public sealed class SubscribePushHandler(
    IUnitOfWork uow,
    ICurrentUserContext userContext,
    IValidator<SubscribePushCommand> validator
) : CommandHandler<SubscribePushCommand>(uow, validator)
{
    protected override async Task Execute(SubscribePushCommand request, CancellationToken ct)
    {
        var accountId = userContext.AccountId ?? throw new UnauthorizedAccessException();

        // Upsert — if the endpoint already exists, skip (idempotent)
        var exists = await Uow.Query<PushSubscription>()
            .AnyAsync(s => s.Endpoint == request.Endpoint, ct);

        if (exists)
            return;

        Uow.Add(new PushSubscription(accountId, request.Endpoint, request.P256dh, request.Auth));
    }
}

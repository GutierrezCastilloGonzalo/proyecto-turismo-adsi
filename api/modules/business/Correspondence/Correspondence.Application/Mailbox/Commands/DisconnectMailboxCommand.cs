using Correspondence.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Correspondence.Application.Mailbox.Commands;

public sealed record DisconnectMailboxCommand(Guid AccountId) : IRequest;

public sealed class DisconnectMailboxCommandValidator : AbstractValidator<DisconnectMailboxCommand>
{
    public DisconnectMailboxCommandValidator() => RuleFor(x => x.AccountId).NotEmpty();
}

public sealed class DisconnectMailboxCommandHandler(
    IUnitOfWork uow,
    IValidator<DisconnectMailboxCommand> validator,
    IMailboxAccountRepository mailboxes,
    IMailboxWatchSignal watchSignal
) : CommandHandler<DisconnectMailboxCommand>(uow, validator)
{
    // Ver ConfigureMailboxCommandHandler: la señal debe salir después del commit.
    public override async Task Handle(DisconnectMailboxCommand request, CancellationToken ct)
    {
        await base.Handle(request, ct);
        watchSignal.NotifyMailboxChanged(request.AccountId);
    }

    protected override async Task Execute(DisconnectMailboxCommand request, CancellationToken ct)
    {
        var mailbox =
            await mailboxes.GetByAccountIdAsync(request.AccountId, ct)
            ?? throw new DomainException("No tienes un buzón de correo configurado.");
        mailbox.Disconnect();
    }
}

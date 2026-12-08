using Correspondence.Domain.Entities;
using Correspondence.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Correspondence.Application.Threads.Commands;

public sealed record MarkThreadReadCommand(Guid AccountId, Guid ThreadId) : IRequest;

public sealed class MarkThreadReadCommandValidator : AbstractValidator<MarkThreadReadCommand>
{
    public MarkThreadReadCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.ThreadId).NotEmpty();
    }
}

public sealed class MarkThreadReadCommandHandler(
    IUnitOfWork uow,
    IValidator<MarkThreadReadCommand> validator,
    IMailboxAccountRepository mailboxes,
    IEmailThreadRepository threads
) : CommandHandler<MarkThreadReadCommand>(uow, validator)
{
    protected override async Task Execute(MarkThreadReadCommand request, CancellationToken ct)
    {
        var mailbox =
            await mailboxes.GetByAccountIdAsync(request.AccountId, ct)
            ?? throw new DomainException("No tienes un buzón de correo configurado.");
        var thread =
            await threads.GetByIdAsync(request.ThreadId, ct) is { } found
            && found.MailboxAccountId == mailbox.Id
                ? found
                : throw NotFoundException.For<EmailThread>(request.ThreadId);
        thread.MarkRead();
    }
}

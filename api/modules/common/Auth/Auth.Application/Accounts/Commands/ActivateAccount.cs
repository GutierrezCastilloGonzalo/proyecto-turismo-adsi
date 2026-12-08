using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record ActivateAccountCommand(Guid Id) : IRequest;

public sealed class ActivateAccountCommandValidator : AbstractValidator<ActivateAccountCommand>
{
    public ActivateAccountCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID de la cuenta es requerido.");
    }
}

public sealed class ActivateAccountCommandHandler(
    IAccountRepository accountRepository,
    IUnitOfWork uow,
    IValidator<ActivateAccountCommand> validator
) : CommandHandler<ActivateAccountCommand>(uow, validator)
{
    protected override async Task Execute(ActivateAccountCommand request, CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(request.Id, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.Id}' no encontrada.");

        account.Activate();
    }
}

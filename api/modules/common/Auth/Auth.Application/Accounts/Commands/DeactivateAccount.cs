using Auth.Application.Services;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record DeactivateAccountCommand(Guid Id) : IRequest;

public sealed class DeactivateAccountCommandValidator : AbstractValidator<DeactivateAccountCommand>
{
    public DeactivateAccountCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID de la cuenta es requerido.");
    }
}

public sealed class DeactivateAccountCommandHandler(
    IAccountRepository accountRepository,
    IApiTokenService apiTokens,
    IUnitOfWork uow,
    IValidator<DeactivateAccountCommand> validator
) : CommandHandler<DeactivateAccountCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateAccountCommand request, CancellationToken ct)
    {
        var account = await accountRepository.FindByIdWithSessionsAsync(request.Id, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.Id}' no encontrada.");

        account.Deactivate();
        await apiTokens.RevokeByAccountAsync(account.Id, ct);
    }
}

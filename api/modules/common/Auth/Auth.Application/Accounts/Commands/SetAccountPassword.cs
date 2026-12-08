using Auth.Application.Services;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record SetAccountPasswordCommand(Guid Id, string Password) : IRequest;

public sealed class SetAccountPasswordCommandValidator
    : AbstractValidator<SetAccountPasswordCommand>
{
    public SetAccountPasswordCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID de la cuenta es requerido.");
        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("La contraseña es requerida.")
            .MinimumLength(6)
            .WithMessage("La contraseña debe tener al menos 6 caracteres.");
    }
}

public sealed class SetAccountPasswordCommandHandler(
    IAccountRepository accountRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork uow,
    IValidator<SetAccountPasswordCommand> validator
) : CommandHandler<SetAccountPasswordCommand>(uow, validator)
{
    protected override async Task Execute(SetAccountPasswordCommand request, CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(request.Id, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.Id}' no encontrada.");

        var hash = passwordHasher.Hash(account, request.Password);
        account.SetPasswordHash(hash);
        account.ClearMustChangePassword();
    }
}

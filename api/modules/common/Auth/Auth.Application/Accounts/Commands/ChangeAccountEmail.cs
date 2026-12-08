using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record ChangeAccountEmailCommand(Guid Id, string Email) : IRequest;

public sealed class ChangeAccountEmailCommandValidator
    : AbstractValidator<ChangeAccountEmailCommand>
{
    public ChangeAccountEmailCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID de la cuenta es requerido.");
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El email es requerido.")
            .EmailAddress()
            .WithMessage("El email debe ser una dirección válida.");
    }
}

public sealed class ChangeAccountEmailCommandHandler(
    IAccountRepository accountRepository,
    IUnitOfWork uow,
    IValidator<ChangeAccountEmailCommand> validator
) : CommandHandler<ChangeAccountEmailCommand>(uow, validator)
{
    protected override async Task Execute(ChangeAccountEmailCommand request, CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(request.Id, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.Id}' no encontrada.");

        var existingWithEmail = await accountRepository.FindByEmailAsync(request.Email, ct);
        if (existingWithEmail is not null && existingWithEmail.Id != account.Id)
            throw new ConflictException($"El correo '{request.Email}' ya se encuentra registrado.");

        account.UpdateEmail(request.Email);
    }
}

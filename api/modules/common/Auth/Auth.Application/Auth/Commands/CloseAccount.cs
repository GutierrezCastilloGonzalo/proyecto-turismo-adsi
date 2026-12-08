using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

/// <summary>
/// Soft-close de la cuenta del usuario autenticado: desactiva el login y revoca sesiones.
/// </summary>
public sealed record CloseAccountCommand(Guid AccountId, string Password) : IRequest;

public sealed class CloseAccountValidator : AbstractValidator<CloseAccountCommand>
{
    public CloseAccountValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class CloseAccountHandler(
    IRepository<Account> accounts,
    IPasswordHasher passwordHasher,
    IApiTokenService apiTokens,
    IUnitOfWork uow,
    IValidator<CloseAccountCommand> validator
) : CommandHandler<CloseAccountCommand>(uow, validator)
{
    protected override async Task Execute(CloseAccountCommand request, CancellationToken ct)
    {
        var account =
            await accounts
                .Query()
                .Include(a => a.Sessions)
                .FirstOrDefaultAsync(a => a.Id == request.AccountId && a.IsActive, ct)
            ?? throw new NotFoundException("Account", request.AccountId.ToString());

        DomainException.ThrowIf(account.IsSystemSeed, "No se puede cerrar la cuenta de sistema.");

        DomainException.ThrowIf(
            !passwordHasher.Verify(account, request.Password),
            "La contraseña es incorrecta."
        );

        account.Deactivate();
        await apiTokens.RevokeByAccountAsync(account.Id, ct);
    }
}

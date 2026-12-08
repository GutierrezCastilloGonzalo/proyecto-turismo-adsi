using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Commands;

public sealed record SetAccountRolesCommand(
    Guid AccountId,
    IReadOnlyList<Guid> RoleIds,
    IReadOnlyList<Guid>? GrantedBranchIds = null
) : IRequest;

public sealed class SetAccountRolesCommandValidator : AbstractValidator<SetAccountRolesCommand>
{
    public SetAccountRolesCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty().WithMessage("El ID de la cuenta es requerido.");
    }
}

public sealed class SetAccountRolesCommandHandler(
    IAccountRepository accountRepository,
    IRoleRepository roleRepository,
    DbContext db,
    IUnitOfWork uow,
    IValidator<SetAccountRolesCommand> validator
) : CommandHandler<SetAccountRolesCommand>(uow, validator)
{
    protected override async Task Execute(SetAccountRolesCommand request, CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.AccountId}' no encontrada.");

        var existingRoles = await db.Set<AccountRole>()
            .Where(ar => ar.AccountId == account.Id)
            .ToListAsync(ct);

        db.Set<AccountRole>().RemoveRange(existingRoles);

        if (request.RoleIds is { Count: > 0 })
        {
            foreach (var roleId in request.RoleIds.Distinct())
            {
                var role = await roleRepository.GetByIdAsync(roleId, ct);
                if (role is null || !role.IsActive)
                    throw new NotFoundException($"Rol con Id '{roleId}' no encontrado o inactivo.");

                db.Set<AccountRole>().Add(new AccountRole(account.Id, role.Id));
            }
        }
    }
}

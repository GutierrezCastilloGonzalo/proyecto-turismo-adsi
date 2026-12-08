using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Commands;

public sealed record DeleteRoleCommand(Guid RoleId) : IRequest;

public sealed class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty().WithMessage("El ID del rol es requerido.");
    }
}

public sealed class DeleteRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork uow)
    : IRequestHandler<DeleteRoleCommand>
{
    public async Task Handle(DeleteRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, ct);
        if (role is null)
            throw new NotFoundException($"Rol con Id '{request.RoleId}' no encontrado.");

        if (role.Name == AppRole.AdminRoleName)
            throw new DomainException("El rol Superadmin no puede ser eliminado.");

        var hasAccounts = await roleRepository.HasAccountsAssignedAsync(role.Id, ct);
        if (hasAccounts)
            throw new DomainException(
                "No se puede eliminar un rol que tiene cuentas de usuario asociadas. Primero reasigna o desvincula las cuentas."
            );

        roleRepository.Remove(role);
        await uow.SaveChangesAsync(ct);
    }
}

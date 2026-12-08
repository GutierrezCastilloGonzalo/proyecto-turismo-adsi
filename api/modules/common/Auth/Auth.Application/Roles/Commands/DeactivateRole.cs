using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Commands;

public sealed record DeactivateRoleCommand(Guid RoleId) : IRequest;

public sealed class DeactivateRoleCommandValidator : AbstractValidator<DeactivateRoleCommand>
{
    public DeactivateRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty().WithMessage("El ID del rol es requerido.");
    }
}

public sealed class DeactivateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork uow)
    : IRequestHandler<DeactivateRoleCommand>
{
    public async Task Handle(DeactivateRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, ct);
        if (role is null)
            throw new NotFoundException($"Rol con Id '{request.RoleId}' no encontrado.");

        if (role.Name == AppRole.AdminRoleName)
            throw new DomainException("El rol Superadmin no puede ser desactivado.");

        role.Deactivate();
        await uow.SaveChangesAsync(ct);
    }
}

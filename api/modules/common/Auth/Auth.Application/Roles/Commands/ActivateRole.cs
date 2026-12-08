using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Commands;

public sealed record ActivateRoleCommand(Guid RoleId) : IRequest;

public sealed class ActivateRoleCommandValidator : AbstractValidator<ActivateRoleCommand>
{
    public ActivateRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty().WithMessage("El ID del rol es requerido.");
    }
}

public sealed class ActivateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork uow)
    : IRequestHandler<ActivateRoleCommand>
{
    public async Task Handle(ActivateRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, ct);
        if (role is null)
            throw new NotFoundException($"Rol con Id '{request.RoleId}' no encontrado.");

        role.Activate();
        await uow.SaveChangesAsync(ct);
    }
}

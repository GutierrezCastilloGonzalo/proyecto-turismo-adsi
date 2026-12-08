using Auth.Application.Dtos;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Commands;

public sealed record UpdateRoleCommand(
    Guid RoleId,
    string Name,
    string? Description,
    IReadOnlyList<UpdateRolePermissionDto>? Permissions
) : IRequest<RoleDto>;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Permissions)
            .Must(perms => perms is null || perms.All(BeAKnownPermission))
            .WithMessage(cmd =>
            {
                var unknown = cmd.Permissions?.FirstOrDefault(p => !BeAKnownPermission(p));
                return unknown is null
                    ? "Permiso desconocido."
                    : $"Permiso desconocido: '{unknown.Resource}:{unknown.Action}'.";
            });
    }

    private static bool BeAKnownPermission(UpdateRolePermissionDto perm) =>
        PermissionsCatalog.AllResources.Any(r =>
            r.Resource == perm.Resource && r.Actions.Any(a => a.Action == perm.Action)
        );
}

public sealed class UpdateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork uow)
    : IRequestHandler<UpdateRoleCommand, RoleDto>
{
    public async Task<RoleDto> Handle(UpdateRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepository.FindByIdWithPermissionsAsync(request.RoleId, ct);
        if (role is null)
            throw new NotFoundException($"Rol con Id '{request.RoleId}' no encontrado.");

        if (role.Name == AppRole.AdminRoleName && request.Name != AppRole.AdminRoleName)
            throw new DomainException("El nombre del rol de Superadmin no puede ser modificado.");

        var existingWithName = await roleRepository.FindByNameAsync(request.Name, ct);
        if (existingWithName is not null && existingWithName.Id != role.Id)
            throw new ConflictException($"Ya existe un rol con el nombre '{request.Name}'.");

        role.Update(request.Name, request.Description);

        if (request.Permissions is not null && role.Name != AppRole.AdminRoleName)
        {
            role.ClearPermissions();
            foreach (var perm in request.Permissions)
            {
                role.GrantPermission(perm.Resource, perm.Action);
            }
        }

        await uow.SaveChangesAsync(ct);

        return role.ToResponse();
    }
}

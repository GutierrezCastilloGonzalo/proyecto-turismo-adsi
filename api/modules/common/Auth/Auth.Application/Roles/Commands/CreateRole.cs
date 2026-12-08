using Auth.Application.Dtos;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Commands;

public sealed record CreateRoleCommand(
    string Name,
    string? Description,
    IReadOnlyList<CreateRolePermissionDto>? Permissions,
    Guid? CreatedBy = null
) : IRequest<Guid>;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleForEach(x => x.Permissions ?? Array.Empty<CreateRolePermissionDto>())
            .Must(BeAKnownPermission)
            .WithMessage((_, perm) => $"Permiso desconocido: '{perm.Resource}:{perm.Action}'.");
    }

    private static bool BeAKnownPermission(CreateRolePermissionDto perm) =>
        PermissionsCatalog.AllResources.Any(r =>
            r.Resource == perm.Resource && r.Actions.Any(a => a.Action == perm.Action)
        );
}

public sealed class CreateRoleCommandHandler(IRoleRepository roleRepository, IUnitOfWork uow)
    : IRequestHandler<CreateRoleCommand, Guid>
{
    public async Task<Guid> Handle(CreateRoleCommand request, CancellationToken ct)
    {
        var existing = await roleRepository.FindByNameAsync(request.Name, ct);
        if (existing is not null)
            throw new ConflictException($"Ya existe un rol con el nombre '{request.Name}'.");

        var role = new AppRole(request.Name, request.Description, request.CreatedBy);

        if (request.Permissions is { Count: > 0 })
        {
            foreach (var perm in request.Permissions)
            {
                role.GrantPermission(perm.Resource, perm.Action);
            }
        }

        roleRepository.Add(role);
        await uow.SaveChangesAsync(ct);

        return role.Id;
    }
}

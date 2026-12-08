using Auth.Application.Dtos;
using Auth.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Auth.Application.Roles.Queries;

public sealed record GetRoleQuery(Guid RoleId) : IRequest<RoleDto>;

public sealed class GetRoleQueryHandler(IRoleRepository roleRepository)
    : IRequestHandler<GetRoleQuery, RoleDto>
{
    public async Task<RoleDto> Handle(GetRoleQuery request, CancellationToken ct)
    {
        var role = await roleRepository.FindByIdWithPermissionsAsync(request.RoleId, ct);
        if (role is null)
            throw new NotFoundException($"Rol con Id '{request.RoleId}' no encontrado.");

        return role.ToResponse();
    }
}

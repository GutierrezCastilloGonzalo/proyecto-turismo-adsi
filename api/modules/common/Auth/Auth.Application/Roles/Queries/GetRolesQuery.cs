using Auth.Application.Dtos;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using MediatR;
using Setup.Domain.Pagination;

namespace Auth.Application.Roles.Queries;

public sealed record GetRolesQuery(
    string? Search = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 50
) : IRequest<PagedResponse<RoleDto>>;

public sealed class GetRolesQueryHandler(IRoleRepository roleRepository)
    : IRequestHandler<GetRolesQuery, PagedResponse<RoleDto>>
{
    public async Task<PagedResponse<RoleDto>> Handle(GetRolesQuery request, CancellationToken ct)
    {
        var allRoles = await roleRepository.ListAllWithPermissionsAsync(ct);

        var query = allRoles.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim();
            query = query.Where(r => r.Name.Contains(s, StringComparison.OrdinalIgnoreCase));
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(r => r.IsActive == request.IsActive.Value);
        }

        var total = query.Count();
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 50 : request.PageSize;

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RoleDto(
                r.Id,
                r.Name,
                r.Description,
                r.IsActive,
                r.CreatedAt,
                r.UpdatedAt,
                r.DeletedAt,
                r.CreatedBy,
                r.Permissions.Select(p => new RolePermissionDto(p.Resource, p.Action, p.Key))
                    .ToList()
            ))
            .ToList();

        return new PagedResponse<RoleDto>(items, total, page, pageSize);
    }
}

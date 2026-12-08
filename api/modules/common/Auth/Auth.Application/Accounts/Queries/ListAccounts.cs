using Auth.Application.Dtos;
using Auth.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using Setup.Domain.Pagination;
using Setup.Domain.Repositories;

namespace Auth.Application.Accounts.Queries;

public sealed record ListPanelUsersQuery(
    string? Search = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 50
) : IRequest<PagedResponse<PanelUserListItemDto>>;

public sealed class ListPanelUsersQueryHandler(IRepository<Account> accounts, DbContext db)
    : IRequestHandler<ListPanelUsersQuery, PagedResponse<PanelUserListItemDto>>
{
    public async Task<PagedResponse<PanelUserListItemDto>> Handle(
        ListPanelUsersQuery request,
        CancellationToken ct
    )
    {
        var query = accounts.Query();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = request.Search.Trim().ToLower();
            var matchingPersonIds = await db.Set<NaturalPerson>()
                .AsNoTracking()
                .Where(p =>
                    p.FirstName.ToLower().Contains(pattern)
                    || (p.FirstLastName != null && p.FirstLastName.ToLower().Contains(pattern))
                    || (p.SecondLastName != null && p.SecondLastName.ToLower().Contains(pattern))
                    || p.DocumentNumber.ToLower().Contains(pattern)
                )
                .Select(p => p.Id)
                .ToListAsync(ct);

            query = query.Where(a =>
                a.Email.ToLower().Contains(pattern)
                || (a.PersonId != null && matchingPersonIds.Contains(a.PersonId.Value))
            );
        }

        if (request.IsActive.HasValue)
            query = query.Where(a => a.IsActive == request.IsActive.Value);

        var total = await query.CountAsync(ct);
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 50 : request.PageSize;

        var list = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var accountIds = list.Select(a => a.Id).ToList();

        var accountRoles = await db.Set<AccountRole>()
            .Where(ar => accountIds.Contains(ar.AccountId))
            .Join(
                db.Set<AppRole>().Where(r => r.IsActive),
                ar => ar.RoleId,
                r => r.Id,
                (ar, r) => new { ar.AccountId, RoleName = r.Name }
            )
            .ToListAsync(ct);

        var rolesByAccount = accountRoles
            .GroupBy(x => x.AccountId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(x => x.RoleName).ToList()
            );

        var personIds = list.Where(a => a.PersonId is not null)
            .Select(a => a.PersonId!.Value)
            .Distinct()
            .ToList();

        var nameRows =
            personIds.Count == 0
                ? []
                : await db.Set<NaturalPerson>()
                    .AsNoTracking()
                    .Where(p => personIds.Contains(p.Id))
                    .Select(p => new
                    {
                        p.Id,
                        p.FirstName,
                        p.FirstLastName,
                        p.SecondLastName,
                    })
                    .ToListAsync(ct);

        var namesByPerson = nameRows.ToDictionary(
            p => p.Id,
            p =>
                string.Join(
                    ' ',
                    new[] { p.FirstName, p.FirstLastName, p.SecondLastName }.Where(x =>
                        !string.IsNullOrWhiteSpace(x)
                    )
                )
        );

        var items = list.Select(a =>
            {
                string? displayName = null;
                if (
                    a.PersonId is { } pid
                    && namesByPerson.TryGetValue(pid, out var name)
                    && !string.IsNullOrWhiteSpace(name)
                )
                    displayName = name;

                return a.ToPanelUserListItem(
                    rolesByAccount.GetValueOrDefault(a.Id) ?? Array.Empty<string>(),
                    displayName
                );
            })
            .ToList();

        return new PagedResponse<PanelUserListItemDto>(items, total, page, pageSize);
    }
}

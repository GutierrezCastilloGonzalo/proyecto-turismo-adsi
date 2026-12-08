using Auth.Application.Accounts;
using Auth.Application.Dtos;
using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Application.Accounts.Queries;

public sealed record GetPanelUserQuery(Guid AccountId) : IRequest<PanelUserListItemDto>;

public sealed class GetPanelUserQueryHandler(IAccountRepository accountRepository, DbContext db)
    : IRequestHandler<GetPanelUserQuery, PanelUserListItemDto>
{
    public async Task<PanelUserListItemDto> Handle(GetPanelUserQuery request, CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, ct);
        if (account is null)
            throw new NotFoundException($"Cuenta con Id '{request.AccountId}' no encontrada.");

        var roleNames = await db.Set<AccountRole>()
            .Where(ar => ar.AccountId == account.Id)
            .Join(
                db.Set<AppRole>().Where(r => r.IsActive),
                ar => ar.RoleId,
                r => r.Id,
                (ar, r) => r.Name
            )
            .ToListAsync(ct);

        string? displayName = null;
        if (account.PersonId is { } personId)
        {
            var natural = await db.Set<NaturalPerson>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == personId, ct);
            displayName = natural?.DisplayName;
        }

        return account.ToPanelUserListItem(roleNames, displayName);
    }
}

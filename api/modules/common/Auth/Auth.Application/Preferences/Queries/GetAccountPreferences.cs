using Auth.Application.Dtos;
using Auth.Application.Preferences;
using Auth.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Application.Preferences.Queries;

public sealed record GetAccountPreferencesQuery(Guid AccountId)
    : IRequest<AccountPreferencesResponse>;

public sealed class GetAccountPreferencesHandler(IUnitOfWork uow)
    : IRequestHandler<GetAccountPreferencesQuery, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        GetAccountPreferencesQuery request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            return AccountPreferencesMapping.Empty();
        }

        return preferences.ToResponse();
    }
}

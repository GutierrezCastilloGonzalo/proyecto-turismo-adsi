using Auth.Application.Dtos;
using Auth.Application.Preferences;
using Auth.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Application.Preferences.Commands;

public sealed record UpdatePinnedDockAppsCommand(
    Guid AccountId,
    IReadOnlyList<string> PinnedDockAppIds
) : IRequest<AccountPreferencesResponse>;

public sealed class UpdatePinnedDockAppsHandler(IUnitOfWork uow)
    : IRequestHandler<UpdatePinnedDockAppsCommand, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        UpdatePinnedDockAppsCommand request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            preferences = new AccountPreferences(
                request.AccountId,
                initialPinned: request.PinnedDockAppIds
            );
            uow.Add(preferences);
        }
        else
        {
            preferences.UpdatePinnedDockApps(request.PinnedDockAppIds);
        }

        await uow.SaveChangesAsync(ct);

        return preferences.ToResponse();
    }
}

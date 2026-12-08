using Auth.Application.Dtos;
using Auth.Application.Preferences;
using Auth.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Application.Preferences.Commands;

public sealed record UpdateLauncherAppOrderCommand(
    Guid AccountId,
    IReadOnlyList<string> LauncherAppOrder
) : IRequest<AccountPreferencesResponse>;

public sealed class UpdateLauncherAppOrderHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateLauncherAppOrderCommand, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        UpdateLauncherAppOrderCommand request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            preferences = new AccountPreferences(
                request.AccountId,
                initialOrder: request.LauncherAppOrder
            );
            uow.Add(preferences);
        }
        else
        {
            preferences.UpdateLauncherOrder(request.LauncherAppOrder);
        }

        await uow.SaveChangesAsync(ct);

        return preferences.ToResponse();
    }
}

public sealed record UpdateThemeCommand(Guid AccountId, string Theme)
    : IRequest<AccountPreferencesResponse>;

public sealed class UpdateThemeHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateThemeCommand, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        UpdateThemeCommand request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            preferences = new AccountPreferences(request.AccountId, theme: request.Theme);
            uow.Add(preferences);
        }
        else
        {
            preferences.UpdateTheme(request.Theme);
        }

        await uow.SaveChangesAsync(ct);

        return preferences.ToResponse();
    }
}

public sealed record UpdateDockVisibilityCommand(Guid AccountId, bool IsDockVisible)
    : IRequest<AccountPreferencesResponse>;

public sealed class UpdateDockVisibilityHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateDockVisibilityCommand, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        UpdateDockVisibilityCommand request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            preferences = new AccountPreferences(
                request.AccountId,
                isDockVisible: request.IsDockVisible
            );
            uow.Add(preferences);
        }
        else
        {
            preferences.UpdateDockVisibility(request.IsDockVisible);
        }

        await uow.SaveChangesAsync(ct);

        return preferences.ToResponse();
    }
}

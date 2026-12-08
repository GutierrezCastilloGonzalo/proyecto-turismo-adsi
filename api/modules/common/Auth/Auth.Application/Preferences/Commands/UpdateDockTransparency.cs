using Auth.Application.Dtos;
using Auth.Application.Preferences;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Application.Preferences.Commands;

public sealed record UpdateDockTransparencyCommand(Guid AccountId, int DockTransparency)
    : IRequest<AccountPreferencesResponse>;

public sealed class UpdateDockTransparencyCommandValidator
    : AbstractValidator<UpdateDockTransparencyCommand>
{
    public UpdateDockTransparencyCommandValidator()
    {
        RuleFor(x => x.DockTransparency).InclusiveBetween(0, 100);
    }
}

public sealed class UpdateDockTransparencyHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateDockTransparencyCommand, AccountPreferencesResponse>
{
    public async Task<AccountPreferencesResponse> Handle(
        UpdateDockTransparencyCommand request,
        CancellationToken ct
    )
    {
        var preferences = await uow.Query<AccountPreferences>()
            .FirstOrDefaultAsync(p => p.AccountId == request.AccountId, ct);

        if (preferences is null)
        {
            preferences = new AccountPreferences(
                request.AccountId,
                dockTransparency: request.DockTransparency
            );
            uow.Add(preferences);
        }
        else
        {
            preferences.UpdateDockTransparency(request.DockTransparency);
        }

        await uow.SaveChangesAsync(ct);
        return preferences.ToResponse();
    }
}

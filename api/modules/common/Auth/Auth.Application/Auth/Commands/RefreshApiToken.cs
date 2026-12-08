using Auth.Application.Dtos;
using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record RefreshApiTokenCommand(string RefreshToken) : IRequest<LoginResponse>;

public sealed class RefreshApiTokenValidator : AbstractValidator<RefreshApiTokenCommand>
{
    public RefreshApiTokenValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshApiTokenHandler(
    IUnitOfWork uow,
    IRepository<Account> accounts,
    IRepository<Session> sessions,
    IApiTokenService apiTokens,
    IValidator<RefreshApiTokenCommand> validator
) : CommandHandler<RefreshApiTokenCommand, LoginResponse>(uow, validator)
{
    protected override async Task<LoginResponse> Execute(
        RefreshApiTokenCommand request,
        CancellationToken ct
    )
    {
        var refreshed = await apiTokens.TryRefreshAsync(request.RefreshToken, ct);
        if (refreshed is null)
            throw new DomainException("Refresh token inválido o expirado.");

        var account = await accounts
            .Query()
            .FirstOrDefaultAsync(a => a.Id == refreshed.AccountId, ct);
        if (account is null || !account.IsActive)
            throw new DomainException("Cuenta inválida o desactivada.");

        var session = await sessions
            .Query()
            .FirstOrDefaultAsync(s => s.Id == refreshed.SessionId, ct);
        if (session is null || !session.IsUsable)
            throw new DomainException("Sesión inválida o expirada.");

        return new LoginResponse(
            session.Id,
            account.Id,
            account.Email,
            session.ExpiresAt,
            refreshed.Tokens.AccessToken,
            refreshed.Tokens.RefreshToken,
            refreshed.Tokens.AccessExpiresAt
        );
    }
}

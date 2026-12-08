using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record LogoutCommand(Guid AccountId, Guid SessionId) : IRequest;

public sealed class LogoutValidator : AbstractValidator<LogoutCommand>
{
    public LogoutValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.SessionId).NotEmpty();
    }
}

public sealed class LogoutHandler(
    IUnitOfWork uow,
    IRepository<Session> sessions,
    IApiTokenService apiTokens,
    IValidator<LogoutCommand> validator
) : CommandHandler<LogoutCommand>(uow, validator)
{
    protected override async Task Execute(LogoutCommand request, CancellationToken ct)
    {
        var session = await sessions
            .Query()
            .FirstOrDefaultAsync(
                s => s.Id == request.SessionId && s.AccountId == request.AccountId,
                ct
            );

        if (session is not null)
        {
            session.Revoke();
            await apiTokens.RevokeBySessionAsync(request.SessionId, ct);
        }
    }
}

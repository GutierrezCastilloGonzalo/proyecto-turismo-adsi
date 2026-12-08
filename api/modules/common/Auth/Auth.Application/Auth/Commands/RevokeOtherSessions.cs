using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record RevokeOtherSessionsCommand(Guid AccountId, Guid CurrentSessionId)
    : IRequest<int>;

public sealed class RevokeOtherSessionsValidator : AbstractValidator<RevokeOtherSessionsCommand>
{
    public RevokeOtherSessionsValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.CurrentSessionId).NotEmpty();
    }
}

public sealed class RevokeOtherSessionsHandler(
    IUnitOfWork uow,
    IRepository<Session> sessions,
    IApiTokenService apiTokens,
    IValidator<RevokeOtherSessionsCommand> validator
) : CommandHandler<RevokeOtherSessionsCommand, int>(uow, validator)
{
    protected override async Task<int> Execute(
        RevokeOtherSessionsCommand request,
        CancellationToken ct
    )
    {
        var list = await sessions
            .Query()
            .Where(s =>
                s.AccountId == request.AccountId
                && s.Id != request.CurrentSessionId
                && s.RevokedAt == null
            )
            .ToListAsync(ct);

        foreach (var session in list)
        {
            session.Revoke();
            await apiTokens.RevokeBySessionAsync(session.Id, ct);
        }

        return list.Count;
    }
}

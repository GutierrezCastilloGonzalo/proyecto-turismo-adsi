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

public sealed record RevokeSessionCommand(Guid AccountId, Guid SessionId) : IRequest<Unit>;

public sealed class RevokeSessionValidator : AbstractValidator<RevokeSessionCommand>
{
    public RevokeSessionValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.SessionId).NotEmpty();
    }
}

public sealed class RevokeSessionHandler(
    IUnitOfWork uow,
    IRepository<Session> sessions,
    IApiTokenService apiTokens,
    IValidator<RevokeSessionCommand> validator
) : CommandHandler<RevokeSessionCommand, Unit>(uow, validator)
{
    protected override async Task<Unit> Execute(RevokeSessionCommand request, CancellationToken ct)
    {
        var session =
            await sessions
                .Query()
                .FirstOrDefaultAsync(
                    s => s.Id == request.SessionId && s.AccountId == request.AccountId,
                    ct
                )
            ?? throw new NotFoundException($"Session {request.SessionId} no encontrada.");

        if (session.IsUsable)
            session.Revoke();

        await apiTokens.RevokeBySessionAsync(request.SessionId, ct);

        return Unit.Value;
    }
}

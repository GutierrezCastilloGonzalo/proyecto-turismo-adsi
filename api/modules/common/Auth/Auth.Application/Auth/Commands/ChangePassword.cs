using Auth.Application.Services;
using Auth.Application.Validation;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record ChangePasswordCommand(
    Guid AccountId,
    Guid? CurrentSessionId,
    string CurrentPassword,
    string NewPassword
) : IRequest;

public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).ApplyPasswordPolicy();
    }
}

public sealed class ChangePasswordHandler(
    IUnitOfWork uow,
    IRepository<Account> accounts,
    IRepository<Session> sessions,
    IApiTokenService apiTokens,
    IPasswordHasher passwordHasher,
    ILogger<ChangePasswordHandler> logger,
    IValidator<ChangePasswordCommand> validator
) : CommandHandler<ChangePasswordCommand>(uow, validator)
{
    protected override async Task Execute(ChangePasswordCommand request, CancellationToken ct)
    {
        var account = await accounts
            .Query()
            .FirstOrDefaultAsync(a => a.Id == request.AccountId, ct);
        if (account is null || !account.IsActive)
            throw new DomainException("Cuenta no encontrada.");

        if (!passwordHasher.Verify(account, request.CurrentPassword))
        {
            logger.LogWarning(
                "Cambio de contraseña fallido: Contraseña actual errónea. AccountId={AccountId}",
                request.AccountId
            );
            throw new DomainException("Contraseña actual incorrecta.");
        }

        account.SetPasswordHash(passwordHasher.Hash(account, request.NewPassword));
        account.ClearMustChangePassword();

        // OWASP A01 / A07: Invalidar todas las demás sesiones activas y sus API tokens
        var otherSessions = await sessions
            .Query()
            .Where(s =>
                s.AccountId == account.Id
                && (request.CurrentSessionId == null || s.Id != request.CurrentSessionId)
                && s.RevokedAt == null
            )
            .ToListAsync(ct);

        foreach (var session in otherSessions)
        {
            session.Revoke();
            await apiTokens.RevokeBySessionAsync(session.Id, ct);
        }

        logger.LogInformation(
            "Contraseña actualizada exitosamente. AccountId={AccountId}, SesionesRevocadas={RevokedCount}",
            account.Id,
            otherSessions.Count
        );
    }
}

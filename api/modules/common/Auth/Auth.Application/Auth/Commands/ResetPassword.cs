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

public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword)
    : IRequest;

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).ApplyPasswordPolicy();
    }
}

public sealed class ResetPasswordHandler(
    IUnitOfWork uow,
    IRepository<Account> accounts,
    IRepository<Session> sessions,
    IPasswordHasher passwordHasher,
    IPasswordResetTokenService tokens,
    IApiTokenService apiTokens,
    ILogger<ResetPasswordHandler> logger,
    IValidator<ResetPasswordCommand> validator
) : CommandHandler<ResetPasswordCommand>(uow, validator)
{
    protected override async Task Execute(ResetPasswordCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (!tokens.TryValidate(email, request.Token, out var accountId, out var nonce))
        {
            logger.LogWarning(
                "Restablecimiento de contraseña fallido: Token inválido o expirado. Email={Email}",
                email
            );
            throw new DomainException("El enlace de restablecimiento no es válido o expiró.");
        }

        var account =
            await accounts.Query().FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, ct)
            ?? throw new DomainException("El enlace de restablecimiento no es válido o expiró.");

        DomainException.ThrowIf(
            !string.Equals(account.Email, email, StringComparison.Ordinal),
            "El enlace de restablecimiento no es válido o expiró."
        );

        DomainException.ThrowIf(
            string.IsNullOrEmpty(account.PasswordResetNonce)
                || !string.Equals(account.PasswordResetNonce, nonce, StringComparison.Ordinal),
            "El enlace de restablecimiento no es válido o expiró."
        );

        account.SetPasswordHash(passwordHasher.Hash(account, request.NewPassword));
        account.ClearMustChangePassword();
        account.ClearPasswordResetNonce();

        var activeSessions = await sessions
            .Query()
            .Where(s => s.AccountId == account.Id && s.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var session in activeSessions)
            session.Revoke();

        await apiTokens.RevokeByAccountAsync(account.Id, ct);

        logger.LogInformation(
            "Contraseña restablecida exitosamente vía token. AccountId={AccountId}, SesionesRevocadas={RevokedCount}",
            account.Id,
            activeSessions.Count
        );
    }
}

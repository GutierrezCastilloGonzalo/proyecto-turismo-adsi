using Auth.Application.Dtos;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record LoginCommand(
    string Email,
    string Password,
    string IpAddress,
    string? UserAgent,
    bool Remember,
    TimeSpan SessionLifetime,
    AuthClientKind ClientKind = AuthClientKind.Browser
) : IRequest<LoginResponse>;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.ClientKind).IsInEnum();
    }
}

public sealed class LoginHandler(
    IUnitOfWork uow,
    IRepository<Account> accounts,
    IPasswordHasher passwordHasher,
    IApiTokenService apiTokens,
    ILogger<LoginHandler> logger,
    IValidator<LoginCommand> validator
) : CommandHandler<LoginCommand, LoginResponse>(uow, validator)
{
    protected override async Task<LoginResponse> Execute(LoginCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await accounts.Query().FirstOrDefaultAsync(a => a.Email == email, ct);

        if (account is null)
        {
            logger.LogWarning("Login fallido: Cuenta no encontrada. Email={Email}", email);
            throw new DomainException("Credenciales inválidas.");
        }

        var now = DateTimeOffset.UtcNow;
        if (account.IsLockedOut(now))
        {
            var remaining = account.LockoutEnd!.Value - now;
            var remainingMinutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            logger.LogWarning(
                "Login fallido: Cuenta bloqueada por intentos fallidos. AccountId={AccountId}, Restante={Minutes}m",
                account.Id,
                remainingMinutes
            );
            throw new DomainException(
                $"Demasiados intentos fallidos. La cuenta está bloqueada temporalmente por {remainingMinutes} minuto(s)."
            );
        }

        if (!passwordHasher.Verify(account, request.Password))
        {
            account.RecordFailedLogin();
            await Uow.SaveChangesAsync(ct);

            logger.LogWarning(
                "Login fallido: Contraseña incorrecta. AccountId={AccountId}, IntentosFallidos={Attempts}",
                account.Id,
                account.AccessFailedCount
            );
            throw new DomainException("Credenciales inválidas.");
        }

        if (!account.IsActive)
        {
            logger.LogWarning(
                "Login fallido: Cuenta desactivada. AccountId={AccountId}",
                account.Id
            );
            throw new DomainException("La cuenta está desactivada. Contacte al administrador.");
        }

        account.ResetFailedLogin();

        var session = account.StartSession(
            request.IpAddress,
            request.UserAgent,
            request.SessionLifetime,
            request.Remember
        );

        string? access = null;
        string? refresh = null;
        DateTimeOffset? accessExp = null;

        if (request.ClientKind == AuthClientKind.Api)
        {
            var pair = await apiTokens.IssuePairAsync(account.Id, session.Id, ct);
            access = pair.AccessToken;
            refresh = pair.RefreshToken;
            accessExp = pair.AccessExpiresAt;
        }

        logger.LogInformation(
            "Login exitoso. AccountId={AccountId}, SessionId={SessionId}",
            account.Id,
            session.Id
        );

        return new LoginResponse(
            session.Id,
            account.Id,
            account.Email,
            session.ExpiresAt,
            access,
            refresh,
            accessExp
        );
    }
}

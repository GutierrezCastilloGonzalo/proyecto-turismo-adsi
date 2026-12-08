using Auth.Application.Options;
using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Commands;

public sealed record RequestPasswordResetCommand(string Email) : IRequest;

public sealed class RequestPasswordResetValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

/// <summary>
/// Anti-enumeración: siempre completa sin error aunque el email no exista.
/// </summary>
public sealed class RequestPasswordResetHandler(
    IUnitOfWork uow,
    IRepository<Account> accounts,
    IPasswordResetTokenService tokens,
    IPasswordResetEmailSender emailSender,
    IOptions<AuthOptions> authOptions,
    ILogger<RequestPasswordResetHandler> logger,
    IValidator<RequestPasswordResetCommand> validator
) : CommandHandler<RequestPasswordResetCommand>(uow, validator)
{
    protected override async Task Execute(RequestPasswordResetCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await accounts
            .Query()
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive, ct);

        if (account is null)
        {
            logger.LogInformation("Password reset solicitado para email sin cuenta activa");
            return;
        }

        var token = tokens.Create(account);
        var frontend = authOptions.Value.FrontendUrl.TrimEnd('/');
        var link =
            $"{frontend}/reset-password?email={Uri.EscapeDataString(account.Email)}&token={Uri.EscapeDataString(token)}";

        await emailSender.SendResetLinkAsync(account.Email, link, ct);
        logger.LogInformation("Password reset enviado para cuenta {AccountId}", account.Id);
    }
}

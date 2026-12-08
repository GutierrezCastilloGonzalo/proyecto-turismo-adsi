using Auth.Application.Services;
using Auth.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;
using Setup.Domain.Repositories;

namespace Auth.Application.Auth.Queries;

public sealed record ValidateResetTokenQuery(string Email, string Token) : IRequest<bool>;

public sealed class ValidateResetTokenValidator : AbstractValidator<ValidateResetTokenQuery>
{
    public ValidateResetTokenValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Token).NotEmpty();
    }
}

public sealed class ValidateResetTokenHandler(
    IPasswordResetTokenService tokens,
    IRepository<Account> accounts,
    IValidator<ValidateResetTokenQuery> validator
) : IRequestHandler<ValidateResetTokenQuery, bool>
{
    public async Task<bool> Handle(ValidateResetTokenQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var email = request.Email.Trim().ToLowerInvariant();
        if (!tokens.TryValidate(email, request.Token, out var accountId, out var nonce))
            return false;

        var account = await accounts
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, ct);

        return account is not null
            && string.Equals(account.Email, email, StringComparison.Ordinal)
            && !string.IsNullOrEmpty(account.PasswordResetNonce)
            && string.Equals(account.PasswordResetNonce, nonce, StringComparison.Ordinal);
    }
}

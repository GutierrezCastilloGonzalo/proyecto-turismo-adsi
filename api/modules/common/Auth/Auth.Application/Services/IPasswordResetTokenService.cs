using Auth.Domain.Entities;

namespace Auth.Application.Services;

public interface IPasswordResetTokenService
{
    string Create(Account account);
    bool TryValidate(string email, string token, out Guid accountId, out string nonce);
}

public interface IPasswordResetEmailSender
{
    Task SendResetLinkAsync(string toEmail, string resetLink, CancellationToken ct = default);
}

public interface IWelcomeEmailSender
{
    Task SendWelcomeAsync(
        string toEmail,
        string displayName,
        Guid accountId,
        CancellationToken ct = default
    );
}

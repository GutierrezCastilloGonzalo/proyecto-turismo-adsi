using Correspondence.Application;
using Microsoft.AspNetCore.DataProtection;

namespace Correspondence.Infrastructure.Security;

/// <summary>
/// Mismo mecanismo que <c>Auth.Infrastructure.Services.DataProtectionPasswordResetTokenService</c>
/// (IDataProtectionProvider), con propósito propio para no mezclar cifrados entre módulos.
/// Requiere que las llaves de Data Protection estén persistidas (ver
/// TourismHub.Infrastructure/DependencyInjection.cs) — de lo contrario, un redeploy o una
/// segunda instancia vuelve indescifrables las contraseñas ya guardadas.
/// </summary>
public sealed class MailboxCredentialProtector : IMailboxCredentialProtector
{
    private const string Purpose = "Correspondence.MailboxAppPassword.v1";
    private readonly IDataProtector _protector;

    public MailboxCredentialProtector(IDataProtectionProvider dataProtectionProvider) =>
        _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string Protect(string plainTextAppPassword) => _protector.Protect(plainTextAppPassword);

    public string Unprotect(string encryptedAppPassword) =>
        _protector.Unprotect(encryptedAppPassword);
}

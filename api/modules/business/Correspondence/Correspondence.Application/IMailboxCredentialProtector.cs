namespace Correspondence.Application;

/// <summary>
/// Cifrado reversible de la contraseña de aplicación. Implementado en Infrastructure con
/// <c>IDataProtectionProvider</c> (mismo mecanismo que el reseteo de contraseña de Auth,
/// propósito propio). El texto plano nunca se persiste ni se devuelve por API.
/// </summary>
public interface IMailboxCredentialProtector
{
    string Protect(string plainTextAppPassword);
    string Unprotect(string encryptedAppPassword);
}

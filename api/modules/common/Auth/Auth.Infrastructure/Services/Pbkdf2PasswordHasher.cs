using System.Security.Cryptography;
using Auth.Application.Services;
using Auth.Domain.Entities;

namespace Auth.Infrastructure.Services;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(Account account, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize
        );
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public bool Verify(Account account, string password)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(account.PasswordHash))
            return false;

        var parts = account.PasswordHash.Split('$', 4);
        if (parts is not ["pbkdf2-sha256", var iterText, var saltB64, var keyB64])
            return false;
        if (!int.TryParse(iterText, out var iterations))
            return false;

        var salt = Convert.FromBase64String(saltB64);
        var expected = Convert.FromBase64String(keyB64);
        var actual = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expected.Length
        );
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

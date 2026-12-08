using System.Security.Cryptography;
using System.Text;

namespace Setup.Application.Sync;

/// <summary>Huella SHA-256 de un payload canónico, usada para el guard de concurrencia optimista preview→apply.</summary>
public static class SyncFingerprint
{
    public static string ComputeSha256(string canonicalPayload) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPayload)));
}

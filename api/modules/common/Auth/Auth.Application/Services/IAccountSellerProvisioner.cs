namespace Auth.Application.Services;

/// <summary>
/// Provee la integración para asegurar que cada cuenta de usuario tenga un asesor (Seller)
/// comercial correspondiente en el módulo de ventas.
/// </summary>
public interface IAccountSellerProvisioner
{
    Task EnsureSellerExistsAsync(Guid personId, Guid accountId, CancellationToken ct = default);
}

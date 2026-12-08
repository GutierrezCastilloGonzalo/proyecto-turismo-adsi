namespace People.Application.Services;

/// <summary>
/// Comprueba si una persona ya tiene roles de negocio (customer, supplier, seller, account).
/// Implementado en TourismHub.Infrastructure.
/// </summary>
public interface IPersonRoleUsage
{
    Task<bool> IsPersonSharedAsync(
        Guid personId,
        Guid? ignoreCustomerId = null,
        Guid? ignoreSupplierId = null,
        Guid? ignoreSellerId = null,
        CancellationToken ct = default
    );
}

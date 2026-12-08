namespace Correspondence.Application;

/// <summary>
/// Resolutor de solo lectura hacia Sales/People (mismo patrón que
/// <c>Auth.Application.Services.IAccountEmailResolver</c>): permite asociar un hilo a un
/// <c>Customer</c> por su correo sin acoplar Correspondence al esquema de Sales.
/// </summary>
public interface ICustomerDirectory
{
    Task<Guid?> FindCustomerIdByEmailAsync(string email, CancellationToken ct = default);
}

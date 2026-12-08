using Correspondence.Application;
using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Application.Common;

namespace Correspondence.Infrastructure.Directory;

/// <summary>
/// Resolutor de solo lectura hacia Sales/People (mismo patrón que
/// <c>Auth.Infrastructure.Services.AccountEmailResolver</c>): Correspondence solo referencia
/// los proyectos Domain de Sales/People, nunca su Infrastructure ni Application.
/// </summary>
public sealed class SalesCustomerDirectory(IUnitOfWork uow) : ICustomerDirectory
{
    public async Task<Guid?> FindCustomerIdByEmailAsync(
        string email,
        CancellationToken ct = default
    )
    {
        var normalized = email.Trim().ToLowerInvariant();
        var personId = await uow.Query<ContactEmail>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.Email == normalized)
            .Select(x => (Guid?)x.PersonId)
            .FirstOrDefaultAsync(ct);
        if (personId is null)
            return null;

        return await uow.Query<Customer>()
            .AsNoTracking()
            .Where(x => x.IsActive && x.PersonId == personId)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);
    }
}

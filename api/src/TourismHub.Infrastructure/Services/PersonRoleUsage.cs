using Auth.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using People.Application.Services;
using Sales.Domain.Entities;
using Suppliers.Domain.Entities;

namespace TourismHub.Infrastructure.Services;

public sealed class PersonRoleUsage(DbContext db) : IPersonRoleUsage
{
    public async Task<bool> IsPersonSharedAsync(
        Guid personId,
        Guid? ignoreCustomerId = null,
        Guid? ignoreSupplierId = null,
        Guid? ignoreSellerId = null,
        CancellationToken ct = default
    )
    {
        var customers = db.Set<Customer>().Where(c => c.PersonId == personId);
        if (ignoreCustomerId is { } customerId)
            customers = customers.Where(c => c.Id != customerId);
        if (await customers.AnyAsync(ct))
            return true;

        var suppliers = db.Set<Supplier>().Where(s => s.PersonId == personId);
        if (ignoreSupplierId is { } supplierId)
            suppliers = suppliers.Where(s => s.Id != supplierId);
        if (await suppliers.AnyAsync(ct))
            return true;

        var sellers = db.Set<Seller>().Where(s => s.PersonId == personId);
        if (ignoreSellerId is { } sellerId)
            sellers = sellers.Where(s => s.Id != sellerId);
        if (await sellers.AnyAsync(ct))
            return true;

        return await db.Set<Account>().AnyAsync(a => a.PersonId == personId, ct);
    }
}

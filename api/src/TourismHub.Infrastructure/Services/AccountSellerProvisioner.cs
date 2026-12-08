using Auth.Application.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace TourismHub.Infrastructure.Services;

public sealed class AccountSellerProvisioner(ISellerRepository sellers) : IAccountSellerProvisioner
{
    public async Task EnsureSellerExistsAsync(
        Guid personId,
        Guid accountId,
        CancellationToken ct = default
    )
    {
        var existing = await sellers.FindByPersonIdAsync(personId, ct);
        if (existing is null)
        {
            var seller = new Seller(personId, accountId);
            sellers.Add(seller);
            return;
        }

        if (existing.AccountId is { } currentAccountId && currentAccountId != accountId)
        {
            throw new ConflictException(
                "Esta persona ya está registrada como asesor con otra cuenta de usuario."
            );
        }

        if (existing.AccountId is null)
        {
            existing.SetAccount(accountId);
        }

        if (!existing.IsActive)
        {
            existing.Activate();
        }
    }
}

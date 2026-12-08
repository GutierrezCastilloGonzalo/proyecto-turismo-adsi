using Auth.Domain.Repositories;
using Sales.Application.Abstractions;
using Setup.Domain.Exceptions;

namespace TourismHub.Infrastructure.Services;

public sealed class SellerAccountBinder(IAccountRepository accounts) : ISellerAccountBinder
{
    public async Task BindAsync(Guid accountId, Guid personId, CancellationToken ct)
    {
        var account =
            await accounts.GetByIdAsync(accountId, ct)
            ?? throw new NotFoundException($"Cuenta con Id '{accountId}' no encontrada.");

        if (account.PersonId is { } existing && existing != personId)
            throw new ConflictException("Esa cuenta ya está vinculada a otra persona.");

        if (account.PersonId is null)
            account.LinkToPerson(personId);
    }

    public async Task UnbindIfMatchesAsync(Guid accountId, Guid personId, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct);
        if (account is null)
            return;
        if (account.PersonId == personId)
            account.UnlinkPerson();
    }
}

using IdentityLookup.Application.Contracts;
using Suppliers.Application.Lookups;
using LookupDomainException = IdentityLookup.Domain.Exceptions.DomainException;
using LookupNotFoundException = IdentityLookup.Domain.Exceptions.NotFoundException;
using SetupDomainException = Setup.Domain.Exceptions.DomainException;
using SetupNotFoundException = Setup.Domain.Exceptions.NotFoundException;

namespace Suppliers.Infrastructure.Lookups;

public sealed class SupplierIdentityLookupAdapter(IIdentityLookup lookup) : ISupplierIdentityLookup
{
    public async Task<SupplierPersonLookup> FindByDniAsync(
        string dni,
        CancellationToken ct = default
    )
    {
        try
        {
            var person = await lookup.FindPersonByDniAsync(dni, ct: ct);
            return new SupplierPersonLookup(
                person.Dni,
                person.Name,
                person.Names,
                person.PaternalSurname,
                person.MaternalSurname
            );
        }
        catch (LookupDomainException ex)
        {
            throw new SetupDomainException(ex.Message, ex.StatusCode, ex.Title);
        }
        catch (LookupNotFoundException ex)
        {
            throw new SetupNotFoundException(ex.Message, ex.Title);
        }
    }

    public async Task<SupplierCompanyLookup> FindByRucAsync(
        string ruc,
        CancellationToken ct = default
    )
    {
        try
        {
            var company = await lookup.FindCompanyByRucAsync(ruc, ct: ct);
            return new SupplierCompanyLookup(company.Ruc, company.BusinessName ?? string.Empty);
        }
        catch (LookupDomainException ex)
        {
            throw new SetupDomainException(ex.Message, ex.StatusCode, ex.Title);
        }
        catch (LookupNotFoundException ex)
        {
            throw new SetupNotFoundException(ex.Message, ex.Title);
        }
    }
}

using IdentityLookup.Application.Contracts;
using IdentityLookup.Application.Features.NaturalPersons;
using IdentityLookup.Application.Features.SunatContributors;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;

namespace IdentityLookup.Application;

public sealed class IdentityLookupService(
    INaturalPersonCacheRepository persons,
    IDniLookupService dniLookup,
    ISunatContributorCacheRepository companies,
    ILegalRepresentativeCacheRepository representatives,
    IRucLookupService rucLookup,
    IIdentityLookupUnitOfWork uow
) : IIdentityLookup
{
    public async Task<ReniecCacheResponse> FindPersonByDniAsync(
        string dni,
        bool forceRefresh = false,
        CancellationToken ct = default
    )
    {
        var person = await FindNaturalPersonByDniQueryHandler.Execute(
            new FindNaturalPersonByDniQuery(dni, forceRefresh),
            persons,
            dniLookup,
            ct
        );
        await uow.SaveChangesAsync(ct);
        return person.ToResponse();
    }

    public async Task<SunatContributorResponse> FindCompanyByRucAsync(
        string ruc,
        bool forceRefresh = false,
        CancellationToken ct = default
    )
    {
        var company = await FindSunatContributorByRucQueryHandler.Execute(
            new FindSunatContributorByRucQuery(ruc, forceRefresh),
            companies,
            representatives,
            rucLookup,
            ct
        );
        await uow.SaveChangesAsync(ct);
        return company.ToResponse();
    }
}

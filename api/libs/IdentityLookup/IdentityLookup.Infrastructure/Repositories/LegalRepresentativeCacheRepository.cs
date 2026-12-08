using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Repositories;

public class LegalRepresentativeCacheRepository(DbContext context)
    : IdentityLookupRepository<LegalRepresentativeCache>(context),
        ILegalRepresentativeCacheRepository;

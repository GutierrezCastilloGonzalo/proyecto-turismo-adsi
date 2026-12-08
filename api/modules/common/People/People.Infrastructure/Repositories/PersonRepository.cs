using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using People.Domain.Enums;
using People.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace People.Infrastructure.Repositories;

public sealed class PersonRepository(DbContext context)
    : EntityRepository<Person>(context),
        IPersonRepository
{
    public Task<NaturalPerson?> FindNaturalByDocumentAsync(
        IdDocumentType documentType,
        string normalizedNumber,
        CancellationToken ct = default
    ) =>
        Context
            .Set<NaturalPerson>()
            .Include(p => p.Addresses)
            .Include(p => p.Phones)
            .Include(p => p.ContactEmails)
            .FirstOrDefaultAsync(
                p =>
                    p.DocumentType == documentType
                    && p.NormalizedDocumentNumber == normalizedNumber,
                ct
            );

    public Task<LegalEntity?> FindLegalByRucAsync(string ruc, CancellationToken ct = default) =>
        Context
            .Set<LegalEntity>()
            .Include(p => p.Addresses)
            .Include(p => p.Phones)
            .Include(p => p.ContactEmails)
            .FirstOrDefaultAsync(p => p.Ruc == ruc, ct);
}

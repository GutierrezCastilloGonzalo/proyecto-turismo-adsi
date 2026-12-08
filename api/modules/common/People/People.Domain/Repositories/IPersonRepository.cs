using People.Domain.Entities;
using People.Domain.Enums;
using Setup.Domain.Repositories;

namespace People.Domain.Repositories;

public interface IPersonRepository : IEntityRepository<Person>
{
    Task<NaturalPerson?> FindNaturalByDocumentAsync(
        IdDocumentType documentType,
        string normalizedNumber,
        CancellationToken ct = default
    );

    Task<LegalEntity?> FindLegalByRucAsync(string ruc, CancellationToken ct = default);
}

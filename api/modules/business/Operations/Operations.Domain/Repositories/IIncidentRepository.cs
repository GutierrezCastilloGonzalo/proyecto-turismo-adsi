using Operations.Domain.Entities;
using Setup.Domain.Repositories;

namespace Operations.Domain.Repositories;

public interface IIncidentRepository : IEntityRepository<Incident>;

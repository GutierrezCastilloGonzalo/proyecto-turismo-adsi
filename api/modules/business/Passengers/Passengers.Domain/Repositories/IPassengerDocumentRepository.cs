using Passengers.Domain.Entities;
using Setup.Domain.Repositories;

namespace Passengers.Domain.Repositories;

public interface IPassengerDocumentRepository : IEntityRepository<PassengerDocument>
{
    /// <summary>Los documentos del pasajero, más nuevos primero. Sin rastreo: es lectura de lista.</summary>
    Task<List<PassengerDocument>> FindByPassengerAsync(
        Guid passengerId,
        CancellationToken ct = default
    );
}

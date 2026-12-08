using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingRepository : IEntityRepository<Booking>
{
    /// <summary>Cuenta las reservas creadas en el año dado — base para el siguiente código secuencial.</summary>
    Task<int> CountByYearAsync(int year, CancellationToken ct = default);
}

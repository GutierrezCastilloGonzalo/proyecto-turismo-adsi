using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface ITourAttributeValueRepository : IEntityRepository<TourAttributeValue>
{
    /// <summary>
    /// Todos los valores habilitados del tour (atraviesa las líneas), con la línea y el valor
    /// global cargados. Es lo que alimenta la matriz del admin y la lista de opciones a cotizar.
    /// </summary>
    Task<IReadOnlyList<TourAttributeValue>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<TourAttributeValue>> ListByLineAsync(
        Guid tourAttributeLineId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Resuelve los valores pedidos en una cotización. Trae la línea cargada porque de ahí sale
    /// el atributo al que pertenece cada valor, necesario para armar la variante.
    /// </summary>
    Task<IReadOnlyList<TourAttributeValue>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    );
}

using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

public sealed class TourServiceRepository(DbContext context)
    : Repository<TourService>(context),
        ITourServiceRepository
{
    public Task<List<TourService>> FindByTourAsync(Guid tourId, CancellationToken ct = default) =>
        Query().AsNoTracking().Where(x => x.TourId == tourId).ToListAsync(ct);

    public async Task ReplaceForTourAsync(
        Guid tourId,
        IReadOnlyCollection<TourService> links,
        CancellationToken ct = default
    )
    {
        // Contrato del repositorio: cada vínculo debe pertenecer al tour indicado por el
        // parámetro. El único llamador arma las filas con request.TourId, pero sin esta
        // comprobación el repositorio permitiría en silencio escribir un vínculo de otro tour.
        DomainException.ThrowIf(
            links.Any(x => x.TourId != tourId),
            "Todos los vínculos deben pertenecer al tour indicado."
        );

        // Sin AsNoTracking: estas filas se van a borrar o modificar, EF necesita seguirlas.
        var existing = await Query().Where(x => x.TourId == tourId).ToListAsync(ct);
        var wanted = links.ToDictionary(x => x.ServiceId);

        foreach (var row in existing)
        {
            if (wanted.TryGetValue(row.ServiceId, out var link))
                row.SetIncluded(link.IsIncluded, link.SortOrder, link.IsOptional);
            else
                Remove(row);
        }

        var existingIds = existing.Select(x => x.ServiceId).ToHashSet();
        foreach (var link in links.Where(x => !existingIds.Contains(x.ServiceId)))
            Add(link);
    }
}

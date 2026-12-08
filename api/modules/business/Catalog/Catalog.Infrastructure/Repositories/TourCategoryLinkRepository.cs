using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

public sealed class TourCategoryLinkRepository(DbContext context)
    : Repository<TourCategoryLink>(context),
        ITourCategoryLinkRepository
{
    public Task<List<TourCategoryLink>> FindByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) => Query().AsNoTracking().Where(x => x.TourId == tourId).ToListAsync(ct);

    public async Task ReplaceForTourAsync(
        Guid tourId,
        IReadOnlyCollection<TourCategoryLink> links,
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

        // Sin AsNoTracking: estas filas se van a borrar, EF necesita seguirlas.
        var existing = await Query().Where(x => x.TourId == tourId).ToListAsync(ct);
        var wantedIds = links.Select(x => x.TourCategoryId).ToHashSet();

        foreach (var row in existing.Where(x => !wantedIds.Contains(x.TourCategoryId)))
            Remove(row);

        var existingIds = existing.Select(x => x.TourCategoryId).ToHashSet();
        foreach (var link in links.Where(x => !existingIds.Contains(x.TourCategoryId)))
            Add(link);
    }
}

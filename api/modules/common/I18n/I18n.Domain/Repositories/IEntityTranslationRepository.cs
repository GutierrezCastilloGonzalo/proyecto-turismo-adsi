using I18n.Domain.Entities;
using Setup.Domain.Repositories;

namespace I18n.Domain.Repositories;

public interface IEntityTranslationRepository : IEntityRepository<EntityTranslation>
{
    Task<EntityTranslation?> FindAsync(
        string entityType,
        Guid entityId,
        string locale,
        string field,
        CancellationToken ct = default
    );

    Task<List<EntityTranslation>> FindForEntityAsync(
        string entityType,
        Guid entityId,
        string? locale = null,
        CancellationToken ct = default
    );

    Task<List<EntityTranslation>> FindForEntitiesAsync(
        IReadOnlyCollection<string> entityTypes,
        IReadOnlyCollection<Guid> entityIds,
        IReadOnlyCollection<string>? locales = null,
        CancellationToken ct = default
    );

    /// <summary>Borrado duro de todas las traducciones de una entidad, en todos los locales.</summary>
    Task<int> DeleteForEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken ct = default
    );

    /// <summary>Borrado duro para varios ids del mismo tipo.</summary>
    Task<int> DeleteForEntitiesAsync(
        string entityType,
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken ct = default
    );
}

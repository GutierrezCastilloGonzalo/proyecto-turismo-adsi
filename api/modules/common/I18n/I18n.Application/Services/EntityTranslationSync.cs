using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;

namespace I18n.Application.Services;

public sealed class EntityTranslationSync(IEntityTranslationRepository repo)
    : IEntityTranslationSync
{
    public async Task UpsertAdminLocaleAsync(
        string entityType,
        Guid entityId,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken ct = default
    )
    {
        var def = TranslatableRegistry.Get(entityType);
        if (def is null || entityId == Guid.Empty)
            return;

        var byKey = values
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key))
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var fieldDef in def.Fields)
        {
            if (!byKey.TryGetValue(fieldDef.Field, out var raw))
                continue;

            var value = raw?.Trim();
            var existing = await repo.FindAsync(
                def.EntityType,
                entityId,
                TranslatableRegistry.AdminLocale,
                fieldDef.Field,
                ct
            );

            if (string.IsNullOrWhiteSpace(value))
            {
                if (existing is not null)
                    repo.Remove(existing);
                continue;
            }

            if (existing is null)
            {
                repo.Add(
                    new EntityTranslation(
                        def.EntityType,
                        entityId,
                        TranslatableRegistry.AdminLocale,
                        fieldDef.Field,
                        value
                    )
                );
                continue;
            }

            if (!string.Equals(existing.Value, value, StringComparison.Ordinal))
                existing.UpdateValue(value);
        }
    }

    public Task DeleteForEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken ct = default
    )
    {
        var def = TranslatableRegistry.Get(entityType);
        if (def is null || entityId == Guid.Empty)
            return Task.CompletedTask;

        return repo.DeleteForEntityAsync(def.EntityType, entityId, ct);
    }

    public Task DeleteForEntitiesAsync(
        string entityType,
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken ct = default
    )
    {
        var def = TranslatableRegistry.Get(entityType);
        if (def is null || entityIds.Count == 0)
            return Task.CompletedTask;

        return repo.DeleteForEntitiesAsync(def.EntityType, entityIds, ct);
    }
}

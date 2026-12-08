using I18n.Domain.Entities;
using I18n.Domain.Translatable;

namespace I18n.Application.EntityTranslations;

public static class EntityTranslationResponseMapper
{
    public static EntityTranslationResponse ToResponse(this EntityTranslation entity) =>
        new(
            entity.Id,
            entity.EntityType,
            entity.EntityId,
            entity.Locale,
            entity.Field,
            entity.Value,
            entity.IsActive,
            entity.CreatedAt
        );

    public static EntityTranslationDetailResponse ToDetailResponse(this EntityTranslation entity) =>
        new(
            entity.Id,
            entity.EntityType,
            entity.EntityId,
            entity.Locale,
            entity.Field,
            entity.Value,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );

    /// <summary>Nombre distinto de ToResponse a propósito: evita ambigüedad al pasarlo como grupo de métodos.</summary>
    public static TranslatableEntityResponse ToRegistryResponse(
        this TranslatableEntityDefinition def
    ) =>
        new(
            def.EntityType,
            def.Label,
            def.Fields.Select(f => new TranslatableFieldResponse(
                    f.Field,
                    f.Label,
                    TranslatableFieldInputInfo.From(f.Input).Code
                ))
                .ToList(),
            def.Locales
        );
}

namespace I18n.Application.EntityTranslations;

public record CreateEntityTranslationDto(
    string EntityType,
    Guid EntityId,
    string Locale,
    string Field,
    string Value
);

public record UpdateEntityTranslationDto(string Value);

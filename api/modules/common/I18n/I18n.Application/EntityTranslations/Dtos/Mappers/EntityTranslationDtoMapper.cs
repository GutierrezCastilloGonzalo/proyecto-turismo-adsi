namespace I18n.Application.EntityTranslations;

public static class EntityTranslationDtoMapper
{
    public static CreateEntityTranslationCommand ToCommand(
        this CreateEntityTranslationDto request
    ) => new(request.EntityType, request.EntityId, request.Locale, request.Field, request.Value);

    public static UpdateEntityTranslationCommand ToCommand(
        this UpdateEntityTranslationDto request,
        Guid id
    ) => new(id, request.Value);
}

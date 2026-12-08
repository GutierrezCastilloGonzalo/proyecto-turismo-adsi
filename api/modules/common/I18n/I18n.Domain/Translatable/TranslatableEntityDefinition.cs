namespace I18n.Domain.Translatable;

/// <summary>Configuración SSOT de una entidad traducible.</summary>
public sealed record TranslatableEntityDefinition(
    string EntityType,
    string Label,
    IReadOnlyList<TranslatableFieldDefinition> Fields,
    IReadOnlyList<string> Locales
);

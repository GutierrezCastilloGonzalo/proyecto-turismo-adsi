namespace I18n.Application.EntityTranslations;

public record EntityTranslationResponse(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string Locale,
    string Field,
    string Value,
    bool IsActive,
    DateTimeOffset CreatedAt
);

public record EntityTranslationDetailResponse(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string Locale,
    string Field,
    string Value,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

/// <summary>Campo traducible tal como lo consume el formulario del admin.</summary>
public record TranslatableFieldResponse(string Field, string Label, string Input);

/// <summary>Entidad traducible del registry, con sus campos y locales de landing.</summary>
public record TranslatableEntityResponse(
    string EntityType,
    string Label,
    IReadOnlyList<TranslatableFieldResponse> Fields,
    IReadOnlyList<string> Locales
);

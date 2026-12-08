namespace Catalog.Application.Languages.Dtos;

public sealed record LanguageResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsDefault,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);

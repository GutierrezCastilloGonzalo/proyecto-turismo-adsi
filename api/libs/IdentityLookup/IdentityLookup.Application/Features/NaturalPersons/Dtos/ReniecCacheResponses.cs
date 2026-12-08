namespace IdentityLookup.Application.Features.NaturalPersons;

public record ReniecCacheResponse(
    Guid Id,
    string Dni,
    string Names,
    string PaternalSurname,
    string MaternalSurname,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

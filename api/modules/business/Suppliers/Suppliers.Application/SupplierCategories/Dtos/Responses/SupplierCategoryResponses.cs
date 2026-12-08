namespace Suppliers.Application.SupplierCategories.Dtos;

public sealed record SupplierCategoryResponse(
    Guid Id,
    string Name,
    string? ColorHex,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);

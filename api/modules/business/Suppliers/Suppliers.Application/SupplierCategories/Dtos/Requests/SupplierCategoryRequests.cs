namespace Suppliers.Application.SupplierCategories.Dtos;

public sealed record CreateSupplierCategoryRequest(string Name, string? ColorHex);

public sealed record UpdateSupplierCategoryRequest(string Name, string? ColorHex);

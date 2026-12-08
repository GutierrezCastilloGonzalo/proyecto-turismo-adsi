namespace Catalog.Application.TourCategoryLinks.Dtos;

public sealed record SetTourCategoriesRequest(IReadOnlyList<Guid> TourCategoryIds);

namespace Catalog.Application.TourTags.Dtos;

public sealed record SetTourTagsRequest(IReadOnlyList<Guid> TagIds);

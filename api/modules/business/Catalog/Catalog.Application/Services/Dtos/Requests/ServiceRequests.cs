namespace Catalog.Application.Services.Dtos;

public sealed record CreateServiceRequest(string Name, string? ServiceType = null);

public sealed record UpdateServiceRequest(string Name, string? ServiceType = null);

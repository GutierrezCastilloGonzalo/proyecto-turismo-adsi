namespace Catalog.Application.Languages.Dtos;

public sealed record CreateLanguageRequest(string Code, string Name);

public sealed record UpdateLanguageRequest(string Name);

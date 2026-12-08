namespace Catalog.Application.Tours.Dtos;

public sealed record CreateTourRequest(string Name, string? Description, int Days, int Nights);

public sealed record UpdateTourRequest(string Name, string? Description, int Days, int Nights);

/// <summary>
/// Secciones a copiar al duplicar un tour. <c>details</c> es siempre obligatoria y no puede
/// omitirse; las claves están en <c>DuplicateTourSections</c>.
/// </summary>
public sealed record DuplicateTourRequest(string? Name, IReadOnlyList<string> Sections);

namespace Setup.Domain.Pagination;

/// <summary>Base para filtros de listados (con o sin paginación).</summary>
public class FilterRequest
{
    public string? Search { get; set; }
    public Guid? Id { get; set; }
    public List<Guid>? Ids { get; set; }
    public bool? IsActive { get; set; }
    public List<Guid>? PreselectedIds { get; set; }

    /// <summary>Campo de orden (whitelist del handler/repo). Solo se aplica el primer valor no vacío.</summary>
    public List<string>? SortBy { get; set; }

    /// <summary>Dirección del primer criterio en <see cref="SortBy"/>; si falta, Asc.</summary>
    public List<SortDirection>? SortDir { get; set; }

    public bool IncludeInactive { get; set; }
    public List<Guid>? ExcludeIds { get; set; }

    /// <summary>
    /// True cuando hay que saltar el filtro global de inactivos (IncludeInactive,
    /// IsActive=false, o PreselectedIds que podrían estar inactivos).
    /// </summary>
    public bool ShouldIgnoreInactiveQueryFilter() =>
        IncludeInactive || IsActive is false || PreselectedIds is { Count: > 0 };

    /// <summary>Solo el primer criterio no vacío (un orden activo por petición, como en Colver).</summary>
    public IReadOnlyList<(string Field, SortDirection Direction)> GetSortCriteria()
    {
        if (SortBy is not { Count: > 0 })
            return [];

        for (var i = 0; i < SortBy.Count; i++)
        {
            var raw = SortBy[i];
            if (string.IsNullOrWhiteSpace(raw))
                continue;

            var dir = SortDir is not null && SortDir.Count > i ? SortDir[i] : SortDirection.Asc;
            return [(raw.Trim(), dir)];
        }

        return [];
    }
}

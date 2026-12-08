namespace IdentityLookup.Domain.Pagination;

public class PagedRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Search { get; set; }
    public bool IncludeInactive { get; set; }
}

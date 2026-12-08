namespace Setup.Domain.Pagination;

/// <summary>Request de listados paginados (page, size, fechas, search vía FilterRequest).</summary>
public class PagedRequest : FilterRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public DateTimeOffset? DateFrom { get; set; }
    public DateTimeOffset? DateTo { get; set; }
}

namespace IdentityLookup.Domain.Pagination;

public class PagedResponse<T>
{
    public List<T> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNext { get; set; }
    public bool HasPrevious { get; set; }

    public PagedResponse() { }

    public PagedResponse(IReadOnlyList<T> items, int total, int page, int pageSize)
    {
        Items = items.ToList();
        Total = total;
        Page = page;
        PageSize = pageSize;
        TotalPages = pageSize > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 0;
        HasNext = Page < TotalPages;
        HasPrevious = Page > 1;
    }
}

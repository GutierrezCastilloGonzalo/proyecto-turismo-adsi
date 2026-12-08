namespace Sales.Application.Abstractions;

public interface ISellerAccountBinder
{
    Task BindAsync(Guid accountId, Guid personId, CancellationToken ct);

    Task UnbindIfMatchesAsync(Guid accountId, Guid personId, CancellationToken ct);
}

namespace IdentityLookup.Application;

public interface IIdentityLookupUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

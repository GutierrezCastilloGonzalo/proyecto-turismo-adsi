namespace Setup.Application.Common;

/// <summary>
/// Abstracción sobre el DbContext de la request.
/// </summary>
public interface IUnitOfWork
{
    IQueryable<T> Query<T>()
        where T : class;
    void Add<T>(T entity)
        where T : class;
    void Remove<T>(T entity)
        where T : class;
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);
    Task RollbackTransactionAsync(CancellationToken ct = default);
    bool IsInTransaction { get; }
}

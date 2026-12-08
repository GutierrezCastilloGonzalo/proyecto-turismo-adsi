namespace Setup.Domain.Repositories;

public interface IRepository<T>
    where T : class
{
    IQueryable<T> Query();
    void Add(T entity);
    void Remove(T entity);
}

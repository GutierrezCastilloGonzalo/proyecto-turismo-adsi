using Microsoft.EntityFrameworkCore;
using Setup.Domain.Repositories;

namespace Setup.Infrastructure.Persistence;

/// <summary>
/// Repositorio genérico. Los repos por entidad heredan y añaden queries de dominio.
/// </summary>
public class Repository<T>(DbContext context) : IRepository<T>
    where T : class
{
    protected DbContext Context { get; } = context;

    public IQueryable<T> Query() => Context.Set<T>().AsQueryable();

    public void Add(T entity) => Context.Set<T>().Add(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);
}

using Microsoft.EntityFrameworkCore;
using Setup.Domain.Repositories;

namespace Setup.Infrastructure.Repositories;

/// <summary>
/// Alias de namespace Colver; la implementación vive en <see cref="Persistence.Repository{T}"/>.
/// </summary>
public class Repository<T>(DbContext context) : Persistence.Repository<T>(context), IRepository<T>
    where T : class;

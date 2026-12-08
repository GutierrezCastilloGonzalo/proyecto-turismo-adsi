using Setup.Domain.Entities;

namespace Setup.Infrastructure.Configuration;

/// <summary>Alias de namespace Colver sobre <see cref="Persistence.BaseEntityConfiguration{T}"/>.</summary>
public abstract class BaseEntityConfiguration<T> : Persistence.BaseEntityConfiguration<T>
    where T : BaseEntity;

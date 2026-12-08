namespace Setup.Domain.Entities;

/// <summary>Marca agregados que usan la columna de sistema xmin de PostgreSQL como token optimista.</summary>
public interface IOptimisticConcurrencyTrackable
{
    uint Version { get; }
}

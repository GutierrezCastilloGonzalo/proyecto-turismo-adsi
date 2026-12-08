using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Setup.Infrastructure.Interceptors;

/// <summary>
/// Normaliza a UTC toda propiedad DateTimeOffset (y nullable) en entidades Added/Modified antes del SaveChanges.
/// </summary>
public sealed class UtcDateTimeOffsetInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is not null)
            NormalizeOffsets(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        if (eventData.Context is not null)
            NormalizeOffsets(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    private static void NormalizeOffsets(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            foreach (var property in entry.Properties)
            {
                if (!property.IsModified && entry.State is not EntityState.Added)
                    continue;

                if (property.CurrentValue is DateTimeOffset dto && dto.Offset != TimeSpan.Zero)
                {
                    property.CurrentValue = dto.ToUniversalTime();
                }
            }
        }
    }
}

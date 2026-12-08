using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Setup.Domain.Entities;

namespace Setup.Infrastructure.Interceptors;

/// <summary>
/// Interceptor EF que aplica el UpdatedAt automáticamente al modificar una entidad.
/// </summary>
public sealed class UpdatedAtStampInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        UpdateTimestamps(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        UpdateTimestamps(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void UpdateTimestamps(DbContext? context)
    {
        if (context is null)
            return;

        foreach (
            var entry in context
                .ChangeTracker.Entries<BaseEntity>()
                .Where(e => e.State == EntityState.Modified)
        )
        {
            entry.Entity.TouchUpdatedAt();
        }
    }
}

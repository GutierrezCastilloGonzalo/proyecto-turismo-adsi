using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using People.Domain.Entities;
using People.Infrastructure.Configuration;

namespace People.Infrastructure.Interceptors;

/// <summary>
/// Sincroniza la shadow property "ChildIsActive" (mapeada a la columna "IsActive" en
/// natural_persons/legal_entities) con Person.IsActive (columna "IsActive" en la tabla padre
/// "people", vía TPT) en cada SaveChanges.
///
/// Es puramente un truco de persistencia: Postgres no puede filtrar un índice único parcial en
/// natural_persons/legal_entities usando la columna "IsActive" de la tabla padre "people" (los
/// índices parciales solo pueden referenciar columnas de la propia tabla), así que se replica el
/// valor en una shadow property de la tabla hija. El dominio (Person/NaturalPerson/LegalEntity)
/// no conoce ni depende de esta propiedad — ver <see cref="People.Infrastructure.Configuration.NaturalPersonConfiguration"/>
/// y <see cref="People.Infrastructure.Configuration.LegalEntityConfiguration"/>.
/// </summary>
public sealed class PersonChildActiveSyncInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        if (eventData.Context is not null)
            SyncShadowActive(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is not null)
            SyncShadowActive(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void SyncShadowActive(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries<Person>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
                continue;

            var shadowProperty = entry.Entity switch
            {
                NaturalPerson => NaturalPersonConfiguration.ShadowIsActiveProperty,
                LegalEntity => LegalEntityConfiguration.ShadowIsActiveProperty,
                _ => null,
            };

            if (shadowProperty is null)
                continue;

            entry.Property(shadowProperty).CurrentValue = entry.Entity.IsActive;
        }
    }
}

using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Setup.Domain.Outbox;
using Storage.Domain;
using Storage.Domain.Events;
using Storage.Domain.ValueObjects;

namespace Storage.Infrastructure.Interceptors;

/// <summary>
/// Pre-flush: por cada entidad <see cref="IFileStorable"/> que se está borrando, encola un
/// <see cref="OrphanedFilesEvent"/> en el outbox con las claves de sus blobs, para que
/// <c>OutboxBatchProcessor</c> los borre del storage externo <b>después</b> del commit y con
/// reintento.
///
/// <para>
/// Resuelve los archivos huérfanos sin el trap del camino ingenuo: borrar el blob inline en el
/// handler ocurre ANTES de <c>SaveChangesAsync</c>, y como <c>CommandHandler.Handle</c> abre
/// transacción real, un rollback posterior deja el archivo borrado y la fila viva apuntando a una
/// URL muerta. Acá el mensaje se agrega a ESTE mismo save: si la transacción revierte, se va con
/// ella y no se borra nada.
/// </para>
///
/// <para>
/// <b>Límites conocidos.</b> (1) Sólo ve entidades que EF tiene trackeadas como <c>Deleted</c>: un
/// borrado por <c>ExecuteDeleteAsync</c> no pasa por acá. (2) Los hijos borrados por cascada en la
/// BD tampoco tienen entry, así que sus blobs no se limpian salvo que el handler los cargue y
/// remueva explícitamente — es exactamente el caso de <c>DeleteTour</c> y sus imágenes. (3) No cubre
/// el <i>reemplazo</i> de un archivo, porque la fila sobrevive.
/// </para>
/// </summary>
public sealed class OrphanedFileCleanupInterceptor : SaveChangesInterceptor
{
    // El reflection por tipo se hace una vez por tipo CLR, no por entidad borrada.
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> StoredFileProps = new();

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (eventData.Context is { } context)
            EnqueueOrphans(context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void EnqueueOrphans(DbContext context)
    {
        var keys = new List<string>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Deleted || entry.Entity is not IFileStorable)
                continue;

            foreach (var prop in PropsOf(entry.Entity.GetType()))
            {
                if (
                    prop.GetValue(entry.Entity) is StoredFile { Url: var url }
                    && !string.IsNullOrWhiteSpace(url)
                )
                    keys.Add(url);
            }
        }

        if (keys.Count == 0)
            return;

        // Un solo mensaje por save: el handler itera. Agregarlo acá es seguro — Add deja el estado
        // en Added de forma síncrona y EF recolecta las entries DESPUÉS de que el interceptor
        // retorna, así que viaja en el mismo batch y en la misma transacción que los borrados.
        var payload = JsonSerializer.Serialize(new OrphanedFilesEvent(keys));
        context.Add(OutboxMessage.Create(OrphanedFilesEvent.Type, payload));
    }

    private static PropertyInfo[] PropsOf(Type entityType) =>
        StoredFileProps.GetOrAdd(
            entityType,
            static t =>
                t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.PropertyType == typeof(StoredFile) && p.CanRead)
                    .ToArray()
        );
}

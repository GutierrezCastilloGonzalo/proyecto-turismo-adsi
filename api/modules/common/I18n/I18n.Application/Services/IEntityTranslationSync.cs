namespace I18n.Application.Services;

/// <summary>
/// Escribe el texto del locale admin (es) de una entidad de negocio, según
/// <see cref="I18n.Domain.Translatable.TranslatableRegistry"/>. No es un espejo: las tablas base
/// no tienen columnas de texto, así que estas filas son el original.
/// Nunca escribe locales de landing: el inglés se gestiona por el CRUD de traducciones.
/// </summary>
public interface IEntityTranslationSync
{
    /// <summary>
    /// Upsert del texto en <c>AdminLocale</c>, sólo para campos declarados en el registry. Las
    /// claves de <paramref name="values"/> se comparan sin distinguir mayúsculas. Un valor vacío
    /// no crea fila; si la fila existía, la elimina.
    ///
    /// No recibe el locale a propósito: un parámetro que siempre toma el mismo valor sería ruido
    /// en cada llamada y abriría la puerta a escribir un locale de landing por esta vía.
    /// </summary>
    Task UpsertAdminLocaleAsync(
        string entityType,
        Guid entityId,
        IReadOnlyDictionary<string, string?> values,
        CancellationToken ct = default
    );

    /// <summary>Borrado duro de todas las traducciones de la entidad. No-op si el tipo no es traducible.</summary>
    Task DeleteForEntityAsync(string entityType, Guid entityId, CancellationToken ct = default);

    /// <summary>Borrado duro en lote para varios ids del mismo tipo.</summary>
    Task DeleteForEntitiesAsync(
        string entityType,
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken ct = default
    );
}
